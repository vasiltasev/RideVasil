using System.Security.Cryptography;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class AccountClosureService : IAccountClosureService
    {
        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private readonly TimeProvider _time;
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        private readonly IAdminRepository _adminRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRideRepository _rideRepository;
        private readonly IRideRequestRepository _rideRequestRepository;
        private readonly INotificationService _notificationService;
        private readonly IWaitlistService _waitlistService;

        public AccountClosureService(
            IAdminRepository adminRepository,
            IUserRepository userRepository,
            IRideRepository rideRepository,
            IRideRequestRepository rideRequestRepository,
            INotificationService notificationService,
            IWaitlistService waitlistService,
            TimeProvider time)
        {
            _time = time;
            _waitlistService = waitlistService;
            _adminRepository = adminRepository;
            _userRepository = userRepository;
            _rideRepository = rideRepository;
            _rideRequestRepository = rideRequestRepository;
            _notificationService = notificationService;
        }

        // Upcoming rides they drive are cancelled, they leave rides they joined, and their personal
        // data is removed. Rides, messages and ratings stay under "Deleted user".
        public async Task<string?> CloseAccountAsync(User user)
        {
            var userId = user.Id;

            // 1. rides they drive that haven't happened yet are cancelled, passengers are told
            foreach (var ride in await _adminRepository.GetRidesByDriverAsync(userId))
            {
                if (ride.Status != RideStatus.Created && ride.Status != RideStatus.Active)
                    continue;

                if (!await _rideRepository.TryChangeStatusAsync(ride.Id, ride.Status, RideStatus.Cancelled))
                    continue;

                await _notificationService.NotifyAsync(
                    ride.RideRequests
                        .Where(r => r.Status == RideRequestStatus.Accepted || r.Status == RideRequestStatus.Pending)
                        .Select(r => r.PassengerId),
                    NotificationTypes.RideCancelled,
                    $"The ride {ride.FromCity?.Name} → {ride.ToCity?.Name} was cancelled because the driver's account was closed",
                    "/",
                    ride.Id);

                await _waitlistService.NotifyRideCancelledAsync(ride);
            }

            // 2. they leave rides they joined (or asked to join) that haven't happened yet; seats go back
            foreach (var request in await _adminRepository.GetRequestsByPassengerAsync(userId))
            {
                var open = request.Ride.Status == RideStatus.Created || request.Ride.Status == RideStatus.Active;
                if (!open || request.Status == RideRequestStatus.Rejected)
                    continue;

                if (!await _rideRequestRepository.TryRejectAsync(request.Id, request.RideId, request.Status))
                    continue;

                if (request.Status == RideRequestStatus.Accepted)
                {
                    await _notificationService.NotifyAsync(
                        new[] { request.Ride.DriverId },
                        NotificationTypes.PassengerLeft,
                        $"A passenger left your ride {request.Ride.FromCity?.Name} → {request.Ride.ToCity?.Name} (their account was closed)",
                        "/my-rides",
                        request.RideId);

                    await _waitlistService.NotifySeatFreedAsync(request.RideId);
                }
            }

            // 3. remove the personal data; rides, messages and ratings stay under "Deleted user"
            var oldPicture = user.ProfilePictureUrl;

            user.Name = "Deleted";
            user.LastName = "user";
            user.Email = $"deleted-{user.Id:N}@deleted.ridefixer";
            user.Phone = "";
            user.ProfilePictureUrl = null;
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            user.IsDeleted = true;
            user.DeletedAt = UtcNow;
            user.IsSuspended = false;
            user.SuspendedAt = null;
            await _userRepository.UpdateAsync(user);

            await _adminRepository.DeletePersonalDataAsync(userId);

            return oldPicture;
        }
    }
}
