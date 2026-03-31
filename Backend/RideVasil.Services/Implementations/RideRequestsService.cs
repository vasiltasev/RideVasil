using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Implementations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Passengers;
using RideVasil.Services.DTOs.RideRequests;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class RideRequestService : IRideRequestService
    {
        private readonly IRideRequestRepository _requestRepository;
        private readonly IRideRepository _rideRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRideRequestRepository _rideRequestRepository;

        public RideRequestService(
            IRideRequestRepository requestRepository,
            IRideRequestRepository rideRequestRepository,
            IRideRepository rideRepository,
            IUserRepository userRepository)
        {
            _requestRepository = requestRepository;
            _rideRepository = rideRepository;
            _userRepository = userRepository;
            _rideRequestRepository = rideRequestRepository;
        }

        public async Task RequestSeatAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.Status != RideStatus.Active)
                throw new BadRequestException("Ride is not active");

            if (ride.DriverId == userId)
                throw new BadRequestException("You cannot request your own ride");


            var existingRequest = await _rideRequestRepository
                .GetByRideAndPassengerAsync(rideId, userId);

            if (existingRequest != null)
                throw new BadRequestException("Ride already requested");

            var rideRequest = new RideRequest
            {
                Id = Guid.NewGuid(),
                RideId = rideId,
                PassengerId = userId,
                Status = RideRequestStatus.Pending
            };

            await _rideRequestRepository.AddAsync(rideRequest);
        }


        public async Task<List<RideRequestResponse>> GetDriverRequestsAsync(Guid driverId)
        {
            var rides = await _rideRepository.GetByDriverIdAsync(driverId);

            var responses = new List<RideRequestResponse>();

            foreach (var ride in rides)
            {
                var requests = await _rideRequestRepository.GetByRideIdAsync(ride.Id);

                foreach (var request in requests)
                {
                    responses.Add(new RideRequestResponse
                    {
                        Id = request.Id,
                        RideId = ride.Id,

                        FromCityId = ride.FromCityId,
                        ToCityId = ride.ToCityId,

                        FromCityName = ride.FromCity.Name,
                        ToCityName = ride.ToCity.Name,

                        DriverName = ride.Driver.Name,
                        DriverLastName = ride.Driver.LastName,
                        DriverId = ride.Driver.Id,

                        DepartureTime = ride.DepartureTime,
                        Status = request.Status,
                        RideStatus = ride.Status,

                        PassengerName = request.Passenger?.Name ?? "Unknown",
                        PassengerLastName = request.Passenger.LastName,
                        PassengerProfilePictureUrl = request.Passenger.ProfilePictureUrl,
                    });
                }
            }

            return responses;
        }


        public async Task<List<RideRequestResponse>> GetRequestsForRideAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Not your ride");

            var requests = await _rideRequestRepository.GetByRideIdAsync(rideId);

            var responses = new List<RideRequestResponse>();

            foreach (var request in requests)
            {
                var passenger = await _userRepository.GetByIdAsync(request.PassengerId);

                responses.Add(new RideRequestResponse
                {
                    Id = request.Id,
                    RideId = ride.Id,
                    FromCityId = ride.FromCityId,
                    ToCityId = ride.ToCityId,
                    DepartureTime = ride.DepartureTime,
                    Status = request.Status,
                    RideStatus = ride.Status,
                    DriverId = ride.Driver.Id,
                    PassengerId = passenger.Id,
                    PassengerName = passenger?.Name ?? "Unknown",
                    PassengerLastName = passenger?.LastName ?? "Unknown",
                    PassengerProfilePictureUrl = passenger?.ProfilePictureUrl,
                });
            }

            return responses;
        }



        public async Task<List<RideRequestResponse>> GetMyRequestsAsync(Guid passengerId)
        {
            var requests = await _rideRequestRepository.GetByPassengerIdAsync(passengerId);

            var responses = new List<RideRequestResponse>();

            foreach (var request in requests)
            {
                var ride = request.Ride;

                if (ride == null)
                    continue;

                responses.Add(new RideRequestResponse
                {
                    Id = request.Id,
                    RideId = ride.Id,

                    FromCityId = ride.FromCityId,
                    ToCityId = ride.ToCityId,

                    FromCityName = ride.FromCity.Name,
                    ToCityName = ride.ToCity.Name,

                    DriverName = ride.Driver.Name,
                    DriverLastName = ride.Driver.LastName,
                    DriverId = ride.Driver.Id,

                    DepartureTime = ride.DepartureTime,
                    Status = request.Status,
                    RideStatus = ride.Status,
                    DriverProfilePictureUrl = ride.Driver.ProfilePictureUrl,
                    Passengers = ride.RideRequests
                    .Where(rr => rr.Status == RideRequestStatus.Accepted)
                    .Select(rr => new PassengerDto
                    {
                        Id = rr.Passenger.Id,
                        Name = rr.Passenger.Name,
                        LastName = rr.Passenger.LastName,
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

        public async Task AcceptAsync(Guid rideRequestId, Guid userId)
        {
            var rideRequest = await _rideRequestRepository.GetByIdAsync(rideRequestId);

            if (rideRequest == null)
                throw new NotFoundException("Ride request not found");

            var ride = await _rideRepository.GetByIdAsync(rideRequest.RideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can accept requests");

            if (rideRequest.Status != RideRequestStatus.Pending)
                throw new BadRequestException("Ride request already processed");

            if (ride.AvailableSeats <= 0)
                throw new BadRequestException("No seats available");

            rideRequest.Status = RideRequestStatus.Accepted;
            await _rideRequestRepository.UpdateAsync(rideRequest);

            ride.AvailableSeats--;

            await _rideRepository.UpdateAsync(ride);
        }


        public async Task LeaveRideAsync(Guid rideId, Guid userId)
        {
            var request = await _rideRequestRepository
                .GetByRideAndPassengerAsync(rideId, userId);

            if (request == null)
                throw new NotFoundException("Ride request not found");

            await CancelByPassengerAsync(request.Id, userId);
        }


        public async Task CancelByPassengerAsync(Guid rideRequestId, Guid userId)
        {
            var rideRequest = await _rideRequestRepository.GetByIdAsync(rideRequestId);

            if (rideRequest == null)
                throw new NotFoundException("Ride request not found");

            if (rideRequest.PassengerId != userId)
                throw new BadRequestException("You can only cancel your own request");

            if (rideRequest.Status == RideRequestStatus.Rejected)
                throw new BadRequestException("Cannot cancel rejected request");

            var ride = await _rideRepository.GetByIdAsync(rideRequest.RideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.Status == RideStatus.Completed)
                throw new BadRequestException("Cannot cancel request for completed ride");

            if (ride.Status == RideStatus.Cancelled)
                throw new BadRequestException("Cannot cancel request for cancelled ride");


            if (rideRequest.Status == RideRequestStatus.Accepted)
            {
                // Restore seat
                ride.AvailableSeats++;
                await _rideRepository.UpdateAsync(ride);
            }

            rideRequest.Status = RideRequestStatus.Rejected;

            await _rideRequestRepository.UpdateAsync(rideRequest);
        }

        public async Task CancelByDriverAsync(Guid rideRequestId, Guid userId)
        {
            var rideRequest = await _rideRequestRepository.GetByIdAsync(rideRequestId);

            if (rideRequest == null)
                throw new NotFoundException("Ride request not found");

            var ride = await _rideRepository.GetByIdAsync(rideRequest.RideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can cancel this request");

            if (ride.Status != RideStatus.Active)
                throw new BadRequestException("Ride is not active");

            if (rideRequest.Status != RideRequestStatus.Accepted)
                throw new BadRequestException("Only accepted requests can be cancelled by driver");

           
            ride.AvailableSeats++;
            await _rideRepository.UpdateAsync(ride);

            rideRequest.Status = RideRequestStatus.Rejected;

            await _rideRequestRepository.UpdateAsync(rideRequest);
        }

        public async Task RejectAsync(Guid rideRequestId, Guid userId)
        {
            var rideRequest = await _rideRequestRepository.GetByIdAsync(rideRequestId);

            if (rideRequest == null)
                throw new NotFoundException("Ride request not found");

            var ride = await _rideRepository.GetByIdAsync(rideRequest.RideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");


            if (ride.DriverId != userId)
                throw new BadRequestException("Only driver can reject requests");

            if (rideRequest.Status != RideRequestStatus.Pending)
                throw new BadRequestException("Ride request already processed");

            rideRequest.Status = RideRequestStatus.Rejected;

            await _rideRequestRepository.UpdateAsync(rideRequest);

            if (rideRequest.Status == RideRequestStatus.Accepted)
            {
                //Restore seat
                ride.AvailableSeats++;

                await _rideRepository.UpdateAsync(ride);
            }
        }

    }
}
