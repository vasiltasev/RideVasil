using System.Globalization;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Rides;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class WaitlistService : IWaitlistService
    {
        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private readonly TimeProvider _time;
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        private readonly IWaitlistRepository _waitlistRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRideRepository _rideRepository;
        private readonly IRideRequestRepository _rideRequestRepository;
        private readonly IUserBlockRepository _blockRepository;
        private readonly INotificationService _notificationService;

        public WaitlistService(
            IWaitlistRepository waitlistRepository,
            IRideRepository rideRepository,
            IRideRequestRepository rideRequestRepository,
            IUserBlockRepository blockRepository,
            INotificationService notificationService,
            IUserRepository userRepository,
            TimeProvider time)
        {
            _time = time;
            _userRepository = userRepository;
            _waitlistRepository = waitlistRepository;
            _rideRepository = rideRepository;
            _rideRequestRepository = rideRequestRepository;
            _blockRepository = blockRepository;
            _notificationService = notificationService;
        }

        public async Task<WaitlistJoinResponse> JoinAsync(Guid userId, Guid rideId)
        {
            await EmailConfirmation.EnsureConfirmedAsync(_userRepository, userId);

            var ride = await _rideRepository.GetByIdAsync(rideId) ?? throw new NotFoundException("Ride not found");

            if (ride.Status != RideStatus.Active || ride.DepartureTime <= UtcNow)
                throw new BadRequestException("This ride is no longer available");

            if (ride.DriverId == userId)
                throw new BadRequestException("You can't join the waiting list of your own ride");

            if (await _rideRequestRepository.GetByRideAndPassengerAsync(rideId, userId) != null)
                throw new BadRequestException("You already requested this ride");

            if (ride.AvailableSeats > 0)
                throw new BadRequestException("This ride has free seats. Request a seat instead.");

            // the same rule as requesting a seat: no block with the driver or a passenger
            var members = (await _rideRequestRepository.GetAcceptedPassengerIds(rideId)).Append(ride.DriverId);
            if (await _blockRepository.AnyBlockBetweenAsync(userId, members))
                throw new BadRequestException("You can't join the waiting list for this ride");

            await _waitlistRepository.JoinAsync(rideId, userId);

            return new WaitlistJoinResponse { Position = await _waitlistRepository.GetPositionAsync(rideId, userId) ?? 1 };
        }

        public async Task LeaveAsync(Guid userId, Guid rideId)
        {
            if (!await _waitlistRepository.LeaveAsync(rideId, userId))
                throw new NotFoundException("You are not on the waiting list for this ride");
        }

        public async Task<List<WaitlistItemResponse>> GetMineAsync(Guid userId)
        {
            var rows = await _waitlistRepository.GetForUserAsync(userId);

            return rows.Select(r => new WaitlistItemResponse
            {
                RideId = r.Ride.Id,
                FromCityId = r.Ride.FromCityId,
                FromCityName = r.Ride.FromCity?.Name ?? "",
                ToCityId = r.Ride.ToCityId,
                ToCityName = r.Ride.ToCity?.Name ?? "",
                DepartureTime = r.Ride.DepartureTime,
                DriverId = r.Ride.DriverId,
                DriverName = r.Ride.Driver?.Name ?? "",
                DriverLastName = r.Ride.Driver?.LastName ?? "",
                DriverProfilePictureUrl = r.Ride.Driver?.ProfilePictureUrl,
                PricePerSeat = r.Ride.PricePerSeat,
                AvailableSeats = r.Ride.AvailableSeats,
                Position = r.Position,
                WaitingCount = r.WaitingCount,
                JoinedAt = r.Entry.CreatedAt
            }).ToList();
        }

        public async Task NotifySeatFreedAsync(Guid rideId)
        {
            try
            {
                var ride = await _rideRepository.GetByIdAsync(rideId);

                if (ride == null || ride.Status != RideStatus.Active || ride.DepartureTime <= UtcNow)
                    return;

                // read the seats fresh: the ride above may be the copy loaded before the seat was freed
                if ((await _rideRepository.GetCurrentSeatsAsync(rideId) ?? 0) <= 0)
                    return;

                var waiting = await _waitlistRepository.GetUserIdsAsync(rideId);
                if (waiting.Count == 0)
                    return;

                // skip people who couldn't take the seat anyway (a block with the driver or a passenger)
                var members = (await _rideRequestRepository.GetAcceptedPassengerIds(rideId)).Append(ride.DriverId).ToList();
                var eligible = new List<Guid>();
                foreach (var userId in waiting)
                {
                    if (!await _blockRepository.AnyBlockBetweenAsync(userId, members))
                        eligible.Add(userId);
                }

                var departure = LocalTime.FromUtc(ride.DepartureTime);
                var when = $"{departure.ToString("ddd d MMM", CultureInfo.GetCultureInfo("en-GB"))} at {departure:HH:mm}";

                // everyone hears at once; the first to request the seat gets it
                await _notificationService.NotifyAsync(
                    eligible,
                    NotificationTypes.WaitlistSeatOpen,
                    $"A seat opened up on {NotificationService.Route(ride)} ({when}). Request it now, first come, first served.",
                    "/waiting-lists",
                    ride.Id);
            }
            catch (Exception ex)
            {
                // the action that freed the seat already succeeded
                Console.Error.WriteLine($"Waiting list could not be notified: {ex.Message}");
            }
        }

        public async Task NotifyRideCancelledAsync(Ride ride, bool rideDeleted = false)
        {
            try
            {
                var waiting = await _waitlistRepository.GetUserIdsAsync(ride.Id);

                await _notificationService.NotifyAsync(
                    waiting,
                    NotificationTypes.WaitlistRideCancelled,
                    $"The ride {NotificationService.Route(ride)} you were waiting for was {(rideDeleted ? "removed" : "cancelled")}",
                    "/",
                    rideDeleted ? null : ride.Id);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Waiting list could not be notified: {ex.Message}");
            }
        }
    }
}
