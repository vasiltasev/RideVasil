using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.RideAlerts;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class RideAlertService : IRideAlertService
    {
        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private readonly TimeProvider _time;
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        public const int MaxAlertsPerUser = 10;

        private readonly IRideAlertRepository _alertRepository;
        private readonly ICityRepository _cityRepository;
        private readonly INotificationService _notificationService;

        public RideAlertService(
            IRideAlertRepository alertRepository,
            ICityRepository cityRepository,
            INotificationService notificationService,
            TimeProvider time)
        {
            _time = time;
            _alertRepository = alertRepository;
            _cityRepository = cityRepository;
            _notificationService = notificationService;
        }

        public async Task<List<RideAlertResponse>> GetMineAsync(Guid userId)
        {
            var alerts = await _alertRepository.GetForUserAsync(userId, DateOnly.FromDateTime(LocalTime.FromUtc(UtcNow)));
            return alerts.Select(ToResponse).ToList();
        }

        public async Task<RideAlertResponse> CreateAsync(Guid userId, CreateRideAlertRequest request)
        {
            if (request.FromCityId == request.ToCityId)
                throw new BadRequestException("From and To cities must be different");

            var from = await _cityRepository.GetByIdAsync(request.FromCityId);
            var to = await _cityRepository.GetByIdAsync(request.ToCityId);

            if (from == null || to == null)
                throw new BadRequestException("Please choose both cities from the list");

            var today = DateOnly.FromDateTime(LocalTime.FromUtc(UtcNow));

            if (request.Date.HasValue && request.Date.Value < today)
                throw new BadRequestException("The date is in the past");

            if (await _alertRepository.ExistsAsync(userId, from.Id, to.Id, request.Date))
                throw new BadRequestException("You already have this alert");

            if (await _alertRepository.CountActiveAsync(userId, today) >= MaxAlertsPerUser)
                throw new BadRequestException($"You can have at most {MaxAlertsPerUser} ride alerts. Delete one in My journeys → Ride alerts.");

            var alert = new RideAlert
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                FromCityId = from.Id,
                ToCityId = to.Id,
                Date = request.Date,
                CreatedAt = UtcNow
            };

            try
            {
                await _alertRepository.AddAsync(alert);
            }
            catch (DbUpdateException)
            {
                // double click: the unique index keeps one copy
                throw new BadRequestException("You already have this alert");
            }

            alert.FromCity = from;
            alert.ToCity = to;
            return ToResponse(alert);
        }

        public async Task DeleteAsync(Guid userId, Guid alertId)
        {
            if (!await _alertRepository.DeleteAsync(alertId, userId))
                throw new NotFoundException("Ride alert not found");
        }

        public async Task NotifyMatchesAsync(Ride ride)
        {
            try
            {
                var departure = LocalTime.FromUtc(ride.DepartureTime);
                var day = DateOnly.FromDateTime(departure);

                var userIds = await _alertRepository.GetMatchingUserIdsAsync(ride.FromCityId, ride.ToCityId, day, ride.DriverId);
                if (userIds.Count == 0)
                    return;

                var en = CultureInfo.GetCultureInfo("en-GB");
                var route = NotificationService.Route(ride);

                // opens the search page with this route and day filled in
                var link = "/?from=" + ride.FromCityId +
                           "&fromName=" + Uri.EscapeDataString(ride.FromCity?.Name ?? "") +
                           "&to=" + ride.ToCityId +
                           "&toName=" + Uri.EscapeDataString(ride.ToCity?.Name ?? "") +
                           "&date=" + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                await _notificationService.NotifyAsync(
                    userIds,
                    NotificationTypes.RideAlert,
                    $"New ride {route} on {departure.ToString("ddd d MMM", en)} at {departure:HH:mm} · {ride.PricePerSeat:0.##} MKD",
                    link.Length <= 200 ? link : "/",
                    ride.Id);
            }
            catch (Exception ex)
            {
                // publishing the ride already succeeded; never fail it because of alerts
                Console.Error.WriteLine($"Ride alerts could not be sent: {ex.Message}");
            }
        }

        private static RideAlertResponse ToResponse(RideAlert a) => new()
        {
            Id = a.Id,
            FromCityId = a.FromCityId,
            FromCityName = a.FromCity?.Name ?? "",
            ToCityId = a.ToCityId,
            ToCityName = a.ToCity?.Name ?? "",
            Date = a.Date,
            CreatedAt = a.CreatedAt
        };
    }
}
