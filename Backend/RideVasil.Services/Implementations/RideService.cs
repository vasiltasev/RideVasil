using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Implementations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Passengers;
using RideVasil.Services.DTOs.Rides;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class RideService : IRideService
    {
        private readonly IRideRepository _rideRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRatingService _ratingService;
        private readonly IRideRequestRepository _rideRequestRepository;
        private readonly IRatingRepository _ratingRepository;
        private readonly IExternalPassengerRepository _externalPassengerRepository;
        private readonly INotificationService _notificationService;
        private readonly IRideAlertService _rideAlertService;
        private readonly IWaitlistService _waitlistService;
        private readonly IWaitlistRepository _waitlistRepository;
        private readonly ICityRepository _cityRepository;
        private readonly TimeProvider _time;

        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;


        public RideService(
            IRideRepository rideRepository,
            IRatingRepository ratingRepository,
            IRideRequestRepository rideRequestRepository,
            IUserRepository userRepository,
            IRatingService ratingService,
            IExternalPassengerRepository externalPassengerRepository,
            INotificationService notificationService,
            IRideAlertService rideAlertService,
            IWaitlistService waitlistService,
            IWaitlistRepository waitlistRepository,
            ICityRepository cityRepository,
            TimeProvider time)
        {
            _time = time;
            _cityRepository = cityRepository;
            _rideAlertService = rideAlertService;
            _waitlistService = waitlistService;
            _waitlistRepository = waitlistRepository;
            _notificationService = notificationService;
            _rideRepository = rideRepository;
            _userRepository = userRepository;
            _ratingService = ratingService;
            _ratingRepository = ratingRepository;
            _rideRequestRepository = rideRequestRepository;
            _externalPassengerRepository = externalPassengerRepository;
        }

        public async Task<Guid> CreateAsync(CreateRideRequest request, Guid driverId)
        {
            await EmailConfirmation.EnsureConfirmedAsync(_userRepository, driverId);

            if (await _cityRepository.GetByIdAsync(request.FromCityId) == null || await _cityRepository.GetByIdAsync(request.ToCityId) == null)
                throw new BadRequestException("Please choose both cities from the list");

            if (request.FromCityId == request.ToCityId)
                throw new BadRequestException("From and To cities must be different");

            var departure = InputRules.Departure(request.DepartureTime);
            InputRules.Seats(request.AvailableSeats);
            var price = InputRules.Price(request.PricePerSeat);
            var notes = InputRules.OptionalText(request.Notes, InputRules.NotesMax, "Notes");
            var carMake = InputRules.CarText(request.CarMake, "Car make");
            var carModel = InputRules.CarText(request.CarModel, "Car model");
            var carYear = InputRules.CarYear(request.CarYear);
            var plate = InputRules.LicensePlate(request.LicensePlate);
            var carColor = InputRules.CarText(request.CarColor, "Car color", InputRules.CarColorMax);

            var offline = request.ExternalPassengers ?? new List<ExternalPassengerCreateDto>();
            InputRules.ExternalPassengerCount(offline.Count);
            var offlineNames = offline
                .Select(p => (Name: InputRules.Name(p.Name, "Passenger first name"), LastName: InputRules.Name(p.LastName, "Passenger last name")))
                .ToList();

            var ride = new Ride
            {
                Id = Guid.NewGuid(),
                DriverId = driverId,
                FromCityId = request.FromCityId,
                ToCityId = request.ToCityId,
                DepartureTime = departure,
                AvailableSeats = request.AvailableSeats,
                PricePerSeat = price,
                Notes = notes,
                Status = RideStatus.Created,

                CarMake = carMake,
                CarModel = carModel,
                CarYear = carYear,
                LicensePlate = plate,
                CarColor = carColor,
                ExternalPassengers = new List<ExternalPassenger>(),

            };

            if (offlineNames.Any())
            {
                foreach (var p in offlineNames)
                {
                    var ext = new ExternalPassenger
                    {
                        Id = Guid.NewGuid(),
                        RideId = ride.Id,
                        Name = p.Name,
                        LastName = p.LastName
                    };

                    ride.ExternalPassengers.Add(ext);
                }
            }

            await _rideRepository.AddAsync(ride);

            return ride.Id;
        }

        public async Task ActivateAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can activate ride");

            if (ride.Status != RideStatus.Created)
                throw new BadRequestException("Ride cannot be activated");

            ride.Status = RideStatus.Active;

            await _rideRepository.UpdateAsync(ride);

            // people with a matching "notify me" alert hear about it right away
            await _rideAlertService.NotifyMatchesAsync(ride);
        }

        public async Task UpdateSeatsAsync(Guid rideId, int newSeats, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can edit seats");

            if (ride.Status == RideStatus.Completed || ride.Status == RideStatus.Cancelled)
                throw new BadRequestException("Cannot edit seats for this ride");

            // AvailableSeats = seats still free for new passengers (accepting a request takes one,
            // a passenger leaving gives one back). 0 means the ride is full.
            InputRules.FreeSeats(newSeats);

            var seatsBefore = ride.AvailableSeats;

            await _rideRepository.SetAvailableSeatsAsync(rideId, newSeats);

            // more free seats: the waiting list hears about it
            if (newSeats > seatsBefore)
                await _waitlistService.NotifySeatFreedAsync(rideId);
        }


        public async Task<List<RideResponse>> GetByDriverAsync(Guid driverId)
{
    var rides = await _rideRepository.GetByDriverIdAsync(driverId);
    var driver = await _userRepository.GetByIdAsync(driverId);
    var waitlistCounts = await _waitlistRepository.GetCountsAsync(rides.Select(r => r.Id));

    var responses = new List<RideResponse>();

    foreach (var ride in rides)
    {
        var requests = await _rideRequestRepository.GetByRideIdAsync(ride.Id);

        var passengers = requests
            .Where(r => r.Status == RideRequestStatus.Accepted)
            .Select(r => new PassengerDto
            {
                Id = r.Passenger.Id,
                Name = r.Passenger.Name,
                LastName = r.Passenger.LastName,
                ProfilePictureUrl = r.Passenger.ProfilePictureUrl
            })
            .ToList();

        responses.Add(new RideResponse
        {
            Id = ride.Id,
            DriverId = ride.DriverId,
            DriverName = ride.Driver.Name,
            DriverLastName = ride.Driver.LastName,
            FromCityId = ride.FromCityId,
            ToCityId = ride.ToCityId,
            FromCityName = ride.FromCity.Name,
            ToCityName = ride.ToCity.Name,
            DepartureTime = ride.DepartureTime,
            AvailableSeats = ride.AvailableSeats,
            PricePerSeat = ride.PricePerSeat,
            Status = ride.Status,
            DriverProfilePictureUrl = driver?.ProfilePictureUrl,
            Passengers = passengers,
            WaitlistCount = waitlistCounts.TryGetValue(ride.Id, out var waiting) ? waiting : 0,
            CarMake = ride.CarMake,
            CarModel = ride.CarModel,
            CarYear = ride.CarYear,
            LicensePlate = ride.LicensePlate,
            CarColor = ride.CarColor,
            ExternalPassengers = ride.ExternalPassengers
            .Select(p => new ExternalPassengerDto
            {
                Id = p.Id,
                Name = p.Name,
                LastName = p.LastName
            })
            .ToList(),
        });
    }

    return responses;
}



        public async Task<List<RideResponse>> GetCompletedRidesForUserAsync(Guid userId)
        {
            var rides = await _rideRepository.GetCompletedRidesForUserAsync(userId);

            var driverRatings = new Dictionary<Guid, double>();

            foreach (var driverId in rides.Select(r => r.DriverId).Distinct())
            {
                driverRatings[driverId] = await _ratingService
                    .GetAverageForUserAsync(driverId);
            }

            return rides.Select(r =>
            {
                var myRequest = r.RideRequests
                    .FirstOrDefault(rr => rr.PassengerId == userId);

                return new RideResponse
                {
                    Id = r.Id,
                    DriverId = r.DriverId,
                    DriverName = r.Driver.Name,
                    DriverLastName = r.Driver.LastName,

                    FromCityId = r.FromCityId,
                    ToCityId = r.ToCityId,
                    FromCityName = r.FromCity.Name,
                    ToCityName = r.ToCity.Name,

                    DepartureTime = r.DepartureTime,
                    Status = r.Status,

                    DriverRating = driverRatings[r.DriverId],
                    AvailableSeats = r.AvailableSeats,
                    PricePerSeat = r.PricePerSeat,
                    Notes = r.Notes,

                    DriverProfilePictureUrl = r.Driver.ProfilePictureUrl,
                    MyRequestStatus = myRequest?.Status,

                    Passengers = r.RideRequests
                        .Where(rr => rr.Status == RideRequestStatus.Accepted)
                        .Select(rr => new PassengerDto
                        {
                            Id = rr.Passenger.Id,
                            Name = rr.Passenger.Name,
                            LastName = rr.Passenger.LastName,
                            ProfilePictureUrl = rr.Passenger.ProfilePictureUrl
                        })
                        .ToList(),

                    ExternalPassengers = r.ExternalPassengers
                        .Select(ep => new ExternalPassengerDto
                        {
                            Id = ep.Id,
                            Name = ep.Name,
                            LastName = ep.LastName
                        })
                        .ToList(),

                    CarMake = r.CarMake,
                    CarModel = r.CarModel,
                    CarYear = r.CarYear,
                    LicensePlate = r.LicensePlate,
                    CarColor = r.CarColor
                };
            }).ToList();
        }


        public async Task UpdateDriverRideAsync(Guid rideId, Guid userId, DriverUpdateRideRequest request)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can edit ride");

            if (ride.Status == RideStatus.Completed || ride.Status == RideStatus.Cancelled)
                throw new BadRequestException("Cannot edit this ride");

            ride.PricePerSeat = InputRules.Price(request.PricePerSeat);
            ride.CarMake = InputRules.CarText(request.CarMake, "Car make");
            ride.CarModel = InputRules.CarText(request.CarModel, "Car model");
            ride.CarYear = InputRules.CarYear(request.CarYear);
            ride.LicensePlate = InputRules.LicensePlate(request.LicensePlate);
            ride.CarColor = InputRules.CarText(request.CarColor, "Car color", InputRules.CarColorMax);
            ride.Notes = InputRules.OptionalText(request.Notes, InputRules.NotesMax, "Notes");

            request.ExternalPassengers ??= new List<UpdateExternalPassengerDto>();
            InputRules.ExternalPassengerCount(request.ExternalPassengers.Count);
            foreach (var p in request.ExternalPassengers)
            {
                p.Name = InputRules.Name(p.Name, "Passenger first name");
                p.LastName = InputRules.Name(p.LastName, "Passenger last name");
            }


            var existingPassengers = await _externalPassengerRepository.GetByRideIdAsync(rideId);

            foreach (var ep in existingPassengers)
            {
                if (!request.ExternalPassengers.Any(x => x.Id == ep.Id))
                {
                    await _externalPassengerRepository.DeleteAsync(ep);
                }
            }

            foreach (var p in request.ExternalPassengers)
            {
                var existing = existingPassengers.FirstOrDefault(x => x.Id == p.Id);

                if (existing == null)
                {
                    await _externalPassengerRepository.AddAsync(new ExternalPassenger
                    {
                        Id = Guid.NewGuid(),
                        RideId = rideId,
                        Name = p.Name,
                        LastName = p.LastName
                    });
                }
                else
                {
                    existing.Name = p.Name;
                    existing.LastName = p.LastName;

                    await _externalPassengerRepository.UpdateAsync(existing);
                }
            }

            await _rideRepository.UpdateAsync(ride);

        }
        public async Task<List<RideResponse>> SearchAsync(RideSearchRequest request, Guid userId)
        {
            if (request.Page <= 0)
                request.Page = 1;

            if (request.PageSize <= 0 || request.PageSize > 50)
                request.PageSize = 10;

            if (request.FromCityId <= 0 || request.ToCityId <= 0)
                throw new BadRequestException("Please choose both cities from the list");

            if (request.DriverGender.HasValue && !Enum.IsDefined(typeof(RideVasil.Domain.Enums.Gender), request.DriverGender.Value))
                throw new BadRequestException("Unknown driver gender");

            if (request.MinSeats.HasValue && request.MinSeats < 1)
                throw new BadRequestException("Minimum seats must be at least 1");

            if (request.MaxPrice.HasValue && request.MaxPrice <= 0)
                throw new BadRequestException("Maximum price must be greater than 0");

            if (request.MinDriverRating.HasValue && (request.MinDriverRating < 1 || request.MinDriverRating > 5))
                throw new BadRequestException("Driver rating must be between 1 and 5");

            // the user picks a day as they see it (North Macedonian time), so search from that local
            // midnight to the next one, converted to UTC (a day is 23 or 25 hours when the clocks change)
            DateTime? departureFromUtc = null;
            DateTime? departureToUtc = null;

            if (request.DepartureDate.HasValue)
            {
                var day = DateOnly.FromDateTime(request.DepartureDate.Value);
                departureFromUtc = LocalTime.StartOfDayUtc(day);
                departureToUtc = LocalTime.StartOfDayUtc(day.AddDays(1));
            }

            var rides = await _rideRepository.SearchAsync(
                request.FromCityId,
                request.ToCityId,
                departureFromUtc,
                departureToUtc,
                RideStatus.Active,
                request.DriverGender,
                request.SortBy,
                request.SortOrder,
                request.MinSeats,
                request.MaxPrice,
                request.MinDriverRating,
                request.Page,
                request.PageSize,
                userId);

            // my place in line on rides that are full
            var waitlistPositions = await _waitlistRepository.GetPositionsAsync(userId, rides.Select(r => r.Id));

            var responses = new List<RideResponse>();

            foreach (var ride in rides)
            {
                var driverRating = await _ratingService
                    .GetAverageForUserAsync(ride.DriverId);

                var driver = await _userRepository.GetByIdAsync(ride.DriverId);

                var rideRequest = await _rideRequestRepository
                    .GetByRideAndPassengerAsync(ride.Id, userId);

                RideRequestStatus? myStatus = rideRequest?.Status;

                var requests = await _rideRequestRepository.GetByRideIdAsync(ride.Id);

                var passengers = requests
                    .Where(r => r.Status == RideRequestStatus.Accepted)
                    .Select(r => new PassengerDto
                    {
                        Id = r.Passenger.Id,
                        Name = r.Passenger.Name,
                        LastName = r.Passenger.LastName,
                        ProfilePictureUrl = r.Passenger.ProfilePictureUrl
                    })
                    .ToList();

                responses.Add(new RideResponse
                {
                    Id = ride.Id,
                    DriverId = ride.DriverId,
                    DriverName = ride.Driver.Name,
                    DriverLastName = ride.Driver.LastName,
                    FromCityId = ride.FromCityId,
                    ToCityId = ride.ToCityId,
                    FromCityName = ride.FromCity.Name,
                    ToCityName = ride.ToCity.Name,
                    DepartureTime = ride.DepartureTime,
                    Status = ride.Status,
                    DriverRating = driverRating,

                    AvailableSeats = ride.AvailableSeats,
                    PricePerSeat = ride.PricePerSeat,
                    Notes = ride.Notes,
                    DriverProfilePictureUrl = driver?.ProfilePictureUrl,

                    CarMake = ride.CarMake,
                    CarModel = ride.CarModel,
                    CarYear = ride.CarYear,
                    LicensePlate = ride.LicensePlate,
                    CarColor = ride.CarColor,

                    MyRequestStatus = myStatus,
                    WaitlistPosition = waitlistPositions.TryGetValue(ride.Id, out var position) ? position : null,

                    Passengers = passengers,
                    ExternalPassengers = ride.ExternalPassengers
                    .Select(p => new ExternalPassengerDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        LastName = p.LastName
                    })
                    .ToList(),
                });
            }

            return responses;
        }



        public async Task<List<PastRideResponse>> GetPastRidesAsync(Guid userId)
        {
            var responses = new List<PastRideResponse>();

            // Driver rides
            var driverRides = await _rideRepository.GetByDriverIdAsync(userId);

            foreach (var ride in driverRides.Where(r => r.Status == RideStatus.Completed))
            {
                var driver = await _userRepository.GetByIdAsync(ride.DriverId);

                responses.Add(new PastRideResponse
                {
                    RideId = ride.Id,
                    FromCityName = ride.FromCity.Name,
                    ToCityName = ride.ToCity.Name,
                    DepartureTime = ride.DepartureTime,
                    IsDriver = true,
                    DriverName = driver?.Name ?? "Unknown",
                    DriverProfilePictureUrl = driver?.ProfilePictureUrl,
                    DriverId = ride.DriverId,
                    ExternalPassengers = ride.ExternalPassengers
                    .Select(p => new ExternalPassengerDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        LastName = p.LastName
                    })
                    .ToList()
                });
            }

            // Passenger rides
            var passengerRequests = await _rideRequestRepository.GetByPassengerIdAsync(userId);

            foreach (var request in passengerRequests.Where(r => r.Status == RideRequestStatus.Accepted))
            {
                var ride = await _rideRepository.GetByIdAsync(request.RideId);

                if (ride == null || ride.Status != RideStatus.Completed)
                    continue;

                var driver = await _userRepository.GetByIdAsync(ride.DriverId);

                responses.Add(new PastRideResponse
                {
                    RideId = ride.Id,
                    FromCityName = ride.FromCity.Name,
                    ToCityName = ride.ToCity.Name,
                    DepartureTime = ride.DepartureTime,
                    IsDriver = false,
                    DriverName = driver?.Name ?? "Unknown",
                    DriverProfilePictureUrl = driver?.ProfilePictureUrl,
                    DriverId = ride.DriverId,
                    ExternalPassengers = ride.ExternalPassengers
                    .Select(p => new ExternalPassengerDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        LastName = p.LastName
                    })
                    .ToList()
                });
            }

            return responses;
        }


        public async Task<RideParticipantsResponse> GetRideParticipantsToRateAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            await EnsureParticipantAsync(ride, userId);

            if (ride.Status != RideStatus.Completed)
                throw new BadRequestException("Ride not completed");

            var driver = await _userRepository.GetByIdAsync(ride.DriverId)
                ?? throw new NotFoundException("Driver not found");

            var requests = await _rideRequestRepository.GetByRideIdAsync(rideId);

            var acceptedPassengers = requests
                .Where(r => r.Status == RideRequestStatus.Accepted)
                .ToList();

            var passengers = new List<ParticipantDto>();

            foreach (var request in acceptedPassengers)
            {
                var passenger = await _userRepository.GetByIdAsync(request.PassengerId);

                // never offer yourself
                if (passenger == null || passenger.Id == userId)
                    continue;

                var alreadyRated = await _ratingRepository
                    .ExistsAsync(rideId, userId, passenger.Id);

                if (alreadyRated)
                    continue;

                passengers.Add(new ParticipantDto
                {
                    Id = passenger.Id,
                    Name = passenger.Name,
                    LastName = passenger.LastName,
                    ProfilePictureUrl = passenger.ProfilePictureUrl
                });
            }

            ParticipantDto? driverDto = null;

            var driverRated = await _ratingRepository
                .ExistsAsync(rideId, userId, ride.DriverId);

            // the driver asking doesn't get themselves back
            if (!driverRated && ride.DriverId != userId)
            {
                driverDto = new ParticipantDto
                {
                    Id = driver.Id,
                    Name = driver.Name,
                    LastName = driver.LastName,
                    ProfilePictureUrl = driver.ProfilePictureUrl
                };
            }

            return new RideParticipantsResponse
            {
                IsDriver = ride.DriverId == userId,
                Driver = driverDto,
                Passengers = passengers
            };
        }

        public async Task<RideParticipantsResponse> GetRideParticipantsAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            await EnsureParticipantAsync(ride, userId);

            if (ride.Status != RideStatus.Completed)
                throw new BadRequestException("Ride is not completed");

            var driver = await _userRepository.GetByIdAsync(ride.DriverId)
                ?? throw new NotFoundException("Driver not found");

            var requests = await _rideRequestRepository.GetByRideIdAsync(rideId);

            var acceptedPassengers = requests
                .Where(r => r.Status == RideRequestStatus.Accepted)
                .ToList();

            var passengers = new List<ParticipantDto>();

            foreach (var request in acceptedPassengers)
            {
                var passenger = await _userRepository.GetByIdAsync(request.PassengerId);

                if (passenger == null)
                    continue;

                passengers.Add(new ParticipantDto
                {
                    Id = passenger.Id,
                    Name = passenger.Name,
                    LastName = passenger.LastName,
                    ProfilePictureUrl = passenger.ProfilePictureUrl
                });
            }

            var externalPassengers = ride.ExternalPassengers
            .Select(p => new ExternalPassengerDto
            {
                Id = p.Id,
                Name = p.Name,
                LastName = p.LastName
            })
            .ToList();

            return new RideParticipantsResponse
            {
                IsDriver = ride.DriverId == userId,

                Driver = new ParticipantDto
                {
                    Id = driver.Id,
                    Name = driver.Name,
                    LastName = driver.LastName,
                    ProfilePictureUrl = driver.ProfilePictureUrl
                },

                Passengers = passengers,

                ExternalPassengers = externalPassengers,
            };
        }
        // only people who were on the ride (the driver or an accepted passenger) may see who else was on it
        private async Task EnsureParticipantAsync(Ride ride, Guid userId)
        {
            if (ride.DriverId == userId)
                return;

            var passengerIds = await _rideRequestRepository.GetAcceptedPassengerIds(ride.Id);

            if (!passengerIds.Contains(userId))
                throw new ForbiddenException("You are not part of this ride");
        }

        public async Task<RideResponse> GetByIdAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            var driver = await _userRepository.GetByIdAsync(ride.DriverId);
            var request = await _rideRequestRepository
            .GetByRideAndPassengerAsync(rideId, userId);

            RideRequestStatus? myStatus = request?.Status;

            var driverRating = await _ratingService
                .GetAverageForUserAsync(ride.DriverId);

            return new RideResponse
            {
                Id = ride.Id,
                DriverId = ride.DriverId,
                DriverName = ride.Driver.Name,
                DriverLastName = ride.Driver.LastName,
                FromCityId = ride.FromCityId,
                ToCityId = ride.ToCityId,
                FromCityName = ride.FromCity.Name,
                ToCityName = ride.ToCity.Name,
                DepartureTime = ride.DepartureTime,
                Status = ride.Status,
                DriverRating = driverRating,
                AvailableSeats = ride.AvailableSeats,
                PricePerSeat = ride.PricePerSeat,
                Notes = ride.Notes,
                DriverProfilePictureUrl = driver?.ProfilePictureUrl,
                MyRequestStatus = myStatus,
                CarMake = ride.CarMake,
                CarModel = ride.CarModel,
                CarYear = ride.CarYear,
                LicensePlate = ride.LicensePlate,
                CarColor = ride.CarColor,
                ExternalPassengers = ride.ExternalPassengers
                .Select(p => new ExternalPassengerDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    LastName = p.LastName
                })
                .ToList(),

            };
        }

        public async Task<List<RideResponse>> GetUpcomingPassengerRidesAsync(Guid userId)
        {
            var rides = await _rideRepository.GetUpcomingForPassengerAsync(userId);

            var responses = new List<RideResponse>();

            foreach (var ride in rides)
            {
                var driverRating = await _ratingService
                    .GetAverageForUserAsync(ride.DriverId);



                responses.Add(new RideResponse
                {
                    Id = ride.Id,
                    DriverId = ride.DriverId,
                    DriverName = ride.Driver.Name,
                    DriverLastName = ride.Driver.LastName,
                    DriverProfilePictureUrl = ride.Driver.ProfilePictureUrl,

                    FromCityName = ride.FromCity.Name,
                    ToCityName = ride.ToCity.Name,

                    DepartureTime = ride.DepartureTime,
                    AvailableSeats = ride.AvailableSeats,
                    PricePerSeat = ride.PricePerSeat,
                    Notes = ride.Notes,

                    Status = ride.Status,
                    DriverRating = driverRating,

                    CarMake = ride.CarMake,
                    CarModel = ride.CarModel,
                    CarYear = ride.CarYear,
                    LicensePlate = ride.LicensePlate,
                    CarColor = ride.CarColor,

                    Passengers = ride.RideRequests
                    .Where(rr => rr.Status == RideRequestStatus.Accepted)
                    .Select(rr => new PassengerDto
                    {
                        Id = rr.Passenger.Id,
                        Name = rr.Passenger.Name,
                        LastName    = rr.Passenger.LastName,
                        RideRequestId = rr.Id,
                        ProfilePictureUrl = rr.Passenger.ProfilePictureUrl
                    })
                    .ToList(),

                    ExternalPassengers = ride.ExternalPassengers
                    .Select(p => new ExternalPassengerDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        LastName = p.LastName
                    })
                    .ToList(),
                });
            }

            return responses;
        }

        public async Task CompleteAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can complete ride");

            if (ride.Status != RideStatus.Active)
                throw new BadRequestException("Only active rides can be completed");

            ride.Status = RideStatus.Completed;

            await _rideRepository.UpdateAsync(ride);

            var passengerIds = (await _rideRequestRepository.GetByRideIdAsync(rideId))
                .Where(r => r.Status == RideRequestStatus.Accepted)
                .Select(r => r.PassengerId);

            await _notificationService.NotifyAsync(
                passengerIds,
                NotificationTypes.RideCompleted,
                $"Your ride {NotificationService.Route(ride)} is complete. Rate your driver!",
                "/rate-rides",
                ride.Id);
        }

        // Run by the background job. A published ride that had passengers (app or offline) is marked
        // completed so everyone can rate; a ride nobody joined, or one that was never published, is cancelled.
        public async Task<int> FinishDepartedRidesAsync(TimeSpan grace)
        {
            var rides = await _rideRepository.GetUnfinishedDepartedBeforeAsync(UtcNow - grace);
            var changed = 0;

            foreach (var ride in rides)
            {
                var route = NotificationService.Route(ride);

                var acceptedIds = ride.RideRequests
                    .Where(r => r.Status == RideRequestStatus.Accepted)
                    .Select(r => r.PassengerId)
                    .ToList();

                var tookPlace = ride.Status == RideStatus.Active &&
                    (acceptedIds.Count > 0 || ride.ExternalPassengers.Any());

                if (tookPlace)
                {
                    // skip it if the driver completed or cancelled it in the meantime
                    if (!await _rideRepository.TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Completed))
                        continue;

                    await _notificationService.NotifyAsync(
                        acceptedIds,
                        NotificationTypes.RideCompleted,
                        $"Your ride {route} is complete. Rate your driver!",
                        "/rate-rides",
                        ride.Id);

                    await _notificationService.NotifyAsync(
                        new[] { ride.DriverId },
                        NotificationTypes.RideAutoCompleted,
                        acceptedIds.Count > 0
                            ? $"Your ride {route} was marked complete automatically. Rate your passengers!"
                            : $"Your ride {route} was marked complete automatically.",
                        acceptedIds.Count > 0 ? "/rate-rides" : "/my-rides",
                        ride.Id);
                }
                else
                {
                    if (!await _rideRepository.TryChangeStatusAsync(ride.Id, ride.Status, RideStatus.Cancelled))
                        continue;

                    // people still waiting for an answer on a ride that never went ahead
                    var pendingIds = ride.RideRequests
                        .Where(r => r.Status == RideRequestStatus.Pending)
                        .Select(r => r.PassengerId);

                    await _notificationService.NotifyAsync(
                        pendingIds,
                        NotificationTypes.RideCancelled,
                        $"The ride {route} expired before your request was accepted",
                        "/",
                        ride.Id);

                    await _notificationService.NotifyAsync(
                        new[] { ride.DriverId },
                        NotificationTypes.RideAutoCancelled,
                        ride.Status == RideStatus.Created
                            ? $"Your ride {route} was cancelled automatically because it was never published"
                            : $"Your ride {route} was cancelled automatically because no passengers joined",
                        "/my-rides",
                        ride.Id);
                }

                changed++;
            }

            return changed;
        }

        public async Task<int> SendDepartureRemindersAsync(TimeSpan before)
        {
            var now = UtcNow;
            var rides = await _rideRepository.GetActiveDepartingBetweenAsync(now, now + before);
            var reminded = 0;

            foreach (var ride in rides)
            {
                var departure = LocalTime.FromUtc(ride.DepartureTime);
                var message = $"Reminder: your ride {NotificationService.Route(ride)} leaves at {departure:HH:mm}";

                var passengerIds = ride.RideRequests
                    .Where(r => r.Status == RideRequestStatus.Accepted)
                    .Select(r => r.PassengerId);

                // once per person and ride; a passenger accepted later still gets theirs on the next run
                reminded += await _notificationService.NotifyOnceAsync(
                    new[] { ride.DriverId }, NotificationTypes.RideReminder, message, "/my-rides", ride.Id);

                reminded += await _notificationService.NotifyOnceAsync(
                    passengerIds, NotificationTypes.RideReminder, message, "/upcoming-rides", ride.Id);
            }

            return reminded;
        }

        public async Task CancelAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can cancel ride");

            if (ride.Status == RideStatus.Completed)
                throw new BadRequestException("Completed ride cannot be cancelled");

            if (ride.Status == RideStatus.Cancelled)
                throw new BadRequestException("Ride already cancelled");

            ride.Status = RideStatus.Cancelled;

            await _rideRepository.UpdateAsync(ride);

            await _waitlistService.NotifyRideCancelledAsync(ride);

            // everyone with an accepted or still-pending request on this ride
            var passengerIds = (await _rideRequestRepository.GetByRideIdAsync(rideId))
                .Where(r => r.Status == RideRequestStatus.Accepted || r.Status == RideRequestStatus.Pending)
                .Select(r => r.PassengerId);

            await _notificationService.NotifyAsync(
                passengerIds,
                NotificationTypes.RideCancelled,
                $"The ride {NotificationService.Route(ride)} was cancelled by the driver",
                "/",
                ride.Id);
        }
    }
}
