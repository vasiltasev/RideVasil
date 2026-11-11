using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Implementations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Passengers;
using RideVasil.Services.DTOs.RideRequests;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class RideRequestService : IRideRequestService
    {
        private readonly IRideRequestRepository _requestRepository;
        private readonly IRideRepository _rideRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRideRequestRepository _rideRequestRepository;
        private readonly INotificationService _notificationService;
        private readonly IUserBlockRepository _blockRepository;
        private readonly IWaitlistService _waitlistService;
        private readonly IWaitlistRepository _waitlistRepository;

        public RideRequestService(
            IRideRequestRepository requestRepository,
            IRideRequestRepository rideRequestRepository,
            IRideRepository rideRepository,
            IUserRepository userRepository,
            INotificationService notificationService,
            IUserBlockRepository blockRepository,
            IWaitlistService waitlistService,
            IWaitlistRepository waitlistRepository)
        {
            _blockRepository = blockRepository;
            _waitlistService = waitlistService;
            _waitlistRepository = waitlistRepository;
            _notificationService = notificationService;
            _requestRepository = requestRepository;
            _rideRepository = rideRepository;
            _userRepository = userRepository;
            _rideRequestRepository = rideRequestRepository;
        }

        public async Task RequestSeatAsync(Guid rideId, Guid userId)
        {
            await EmailConfirmation.EnsureConfirmedAsync(_userRepository, userId);

            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.Status != RideStatus.Active)
                throw new BadRequestException("Ride is not active");

            if (ride.DriverId == userId)
                throw new BadRequestException("You cannot request your own ride");

            // a block between you and the driver or a passenger (neutral message; nobody is told about blocks)
            var members = (await _rideRequestRepository.GetAcceptedPassengerIds(rideId)).Append(ride.DriverId);
            if (await _blockRepository.AnyBlockBetweenAsync(userId, members))
                throw new BadRequestException("You can't request a seat on this ride");


            var existingRequest = await _rideRequestRepository
                .GetByRideAndPassengerAsync(rideId, userId);

            if (existingRequest != null)
                throw new BadRequestException("Ride already requested");

            // a full ride takes a waiting list instead (a request could never be accepted)
            if (ride.AvailableSeats <= 0)
                throw new BadRequestException("This ride is full. Join the waiting list instead.");

            var rideRequest = new RideRequest
            {
                Id = Guid.NewGuid(),
                RideId = rideId,
                PassengerId = userId,
                Status = RideRequestStatus.Pending
            };

            try
            {
                await _rideRequestRepository.AddAsync(rideRequest);
            }
            catch (DbUpdateException)
            {
                // the same passenger sent two requests at the same moment; the unique index keeps one
                throw new BadRequestException("Ride already requested");
            }

            // they got their request in, so they no longer wait
            await _waitlistRepository.LeaveAsync(rideId, userId);

            var passenger = await _userRepository.GetByIdAsync(userId);
            await _notificationService.NotifyAsync(
                new[] { ride.DriverId },
                NotificationTypes.RequestReceived,
                $"{passenger?.Name} {passenger?.LastName} requested a seat on {NotificationService.Route(ride)}",
                "/my-rides",
                ride.Id);
        }



        public async Task<List<RideRequestResponse>> GetRequestsForRideAsync(Guid rideId, Guid userId)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId);

            if (ride == null)
                throw new NotFoundException("Ride not found");

            if (ride.DriverId != userId)
                throw new ForbiddenException("Not your ride");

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
                    PassengerId = request.PassengerId,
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

            // never put two people who blocked each other in the same ride
            var members = (await _rideRequestRepository.GetAcceptedPassengerIds(ride.Id)).Append(ride.DriverId);
            if (await _blockRepository.AnyBlockBetweenAsync(rideRequest.PassengerId, members))
                throw new BadRequestException("This passenger can't join this ride");

            // the checks above give quick messages; this one is the real guard against two accepts at once
            var result = await _rideRequestRepository.TryAcceptAsync(rideRequest.Id, ride.Id);

            if (result == AcceptResult.NotPending)
                throw new BadRequestException("Ride request already processed");

            if (result == AcceptResult.NoSeats)
                throw new BadRequestException("No seats available");

            await _notificationService.NotifyAsync(
                new[] { rideRequest.PassengerId },
                NotificationTypes.RequestAccepted,
                $"{ride.Driver?.Name} accepted your request for {NotificationService.Route(ride)}",
                "/upcoming-rides",
                ride.Id);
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


            var wasAccepted = rideRequest.Status == RideRequestStatus.Accepted;

            // cancels the request and, if it was accepted, gives the seat back - in one step
            if (!await _rideRequestRepository.TryRejectAsync(rideRequest.Id, ride.Id, rideRequest.Status))
                throw new BadRequestException("This request was just changed. Please refresh and try again.");

            if (wasAccepted)
                await _waitlistService.NotifySeatFreedAsync(ride.Id);

            var passenger = await _userRepository.GetByIdAsync(userId);
            var name = $"{passenger?.Name} {passenger?.LastName}";
            await _notificationService.NotifyAsync(
                new[] { ride.DriverId },
                wasAccepted ? NotificationTypes.PassengerLeft : NotificationTypes.RequestCancelled,
                wasAccepted
                    ? $"{name} left your ride {NotificationService.Route(ride)}"
                    : $"{name} cancelled their request for {NotificationService.Route(ride)}",
                "/my-rides",
                ride.Id);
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

           
            if (!await _rideRequestRepository.TryRejectAsync(rideRequest.Id, ride.Id, RideRequestStatus.Accepted))
                throw new BadRequestException("This passenger already left the ride.");

            await _waitlistService.NotifySeatFreedAsync(ride.Id);

            await _notificationService.NotifyAsync(
                new[] { rideRequest.PassengerId },
                NotificationTypes.RemovedFromRide,
                $"You were removed from the ride {NotificationService.Route(ride)}",
                "/my-requests",
                ride.Id);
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

            // only while still pending, so a request accepted meanwhile is not rejected without its seat
            if (!await _rideRequestRepository.TryRejectAsync(rideRequest.Id, ride.Id, RideRequestStatus.Pending))
                throw new BadRequestException("Ride request already processed");

            await _notificationService.NotifyAsync(
                new[] { rideRequest.PassengerId },
                NotificationTypes.RequestDeclined,
                $"Your request for {NotificationService.Route(ride)} was declined",
                "/my-requests",
                ride.Id);
        }

    }
}
