using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Implementations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Passengers;
using RideVasil.Services.DTOs.Rides;
using RideVasil.Services.Exceptions;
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


        public RideService(
            IRideRepository rideRepository,
            IRatingRepository ratingRepository,
            IRideRequestRepository rideRequestRepository,
            IUserRepository userRepository,
            IRatingService ratingService,
            IExternalPassengerRepository externalPassengerRepository)
        {
            _rideRepository = rideRepository;
            _userRepository = userRepository;
            _ratingService = ratingService;
            _ratingRepository = ratingRepository;
            _rideRequestRepository = rideRequestRepository;
            _externalPassengerRepository = externalPassengerRepository;
        }

        public async Task<Guid> CreateAsync(CreateRideRequest request, Guid driverId)
        {
            if (request.FromCityId == request.ToCityId)
                throw new BadRequestException("From and To cities must be different");

            if (request.DepartureTime <= DateTime.UtcNow)
                throw new BadRequestException("Departure time must be in the future");

            if (request.AvailableSeats <= 0)
                throw new BadRequestException("Available seats must be greater than 0");

            if (request.PricePerSeat <= 0)
                throw new BadRequestException("Price per seat must be greater than 0");

            var ride = new Ride
            {
                Id = Guid.NewGuid(),
                DriverId = driverId,
                FromCityId = request.FromCityId,
                ToCityId = request.ToCityId,
                DepartureTime = request.DepartureTime,
                AvailableSeats = request.AvailableSeats,
                PricePerSeat = request.PricePerSeat,
                Notes = request.Notes,
                Status = RideStatus.Created,

                CarMake = request.CarMake,
                CarModel = request.CarModel,
                CarYear = request.CarYear,
                LicensePlate = request.LicensePlate,
                CarColor = request.CarColor,
                ExternalPassengers = new List<ExternalPassenger>(),

            };

            if (request.ExternalPassengers != null && request.ExternalPassengers.Any())
            {
                foreach (var p in request.ExternalPassengers)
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

            if (newSeats <= 0)
                throw new BadRequestException("Seats must be greater than 0");

            var acceptedCount = await _rideRequestRepository.CountAcceptedAsync(rideId);

            if (newSeats < acceptedCount)
                throw new BadRequestException("Cannot reduce seats below accepted passengers");

            ride.AvailableSeats = newSeats;

            await _rideRepository.UpdateAsync(ride);
        }


        public async Task<List<RideResponse>> GetByDriverAsync(Guid driverId)
{
    var rides = await _rideRepository.GetByDriverIdAsync(driverId);
    var driver = await _userRepository.GetByIdAsync(driverId);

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

            if (request.PricePerSeat <= 0)
                throw new BadRequestException("Price per seat must be greater than 0");

            ride.CarMake = request.CarMake;
            ride.CarModel = request.CarModel;
            ride.CarYear = request.CarYear;
            ride.LicensePlate = request.LicensePlate;
            ride.CarColor = request.CarColor;
            ride.PricePerSeat = request.PricePerSeat;
            ride.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes;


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

            DateTime? departureDateUtc = null;

            if (request.DepartureDate.HasValue)
            {
                departureDateUtc = DateTime.SpecifyKind(
                    request.DepartureDate.Value,
                    DateTimeKind.Utc);
            }

            var rides = await _rideRepository.SearchAsync(
                request.FromCityId,
                request.ToCityId,
                departureDateUtc,
                RideStatus.Active,
                request.DriverGender,
                request.SortBy,
                request.SortOrder,
                request.Page,
                request.PageSize);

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

            if (ride.Status != RideStatus.Completed)
                throw new BadRequestException("Ride not completed");

            var driver = await _userRepository.GetByIdAsync(ride.DriverId);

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

            ParticipantDto driverDto = null;

            var driverRated = await _ratingRepository
                .ExistsAsync(rideId, userId, ride.DriverId);

            if (!driverRated)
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

            if (ride.Status != RideStatus.Completed)
                throw new BadRequestException("Ride is not completed");

            var driver = await _userRepository.GetByIdAsync(ride.DriverId);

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
        }
    }
}
