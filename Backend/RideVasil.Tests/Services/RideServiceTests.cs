using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Passengers;
using RideVasil.Services.DTOs.Rides;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for RideService: creating, publishing, editing, completing and cancelling rides,
    // plus the two background jobs (auto-finish and departure reminders).
    public class RideServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IExternalPassengerRepository _offlinePassengers = Substitute.For<IExternalPassengerRepository>();
        private readonly INotificationService _notifications = Substitute.For<INotificationService>();
        private readonly IRideAlertService _alerts = Substitute.For<IRideAlertService>();
        private readonly IWaitlistService _waitlist = Substitute.For<IWaitlistService>();
        private readonly ICityRepository _cities = Substitute.For<ICityRepository>();
        private readonly RideService _service;

        private readonly Guid _driverId = Guid.NewGuid();
        private readonly Guid _ana = Guid.NewGuid();
        private readonly Guid _bojan = Guid.NewGuid();
        private readonly Guid _cveta = Guid.NewGuid();

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        public RideServiceTests()
        {
            _service = new RideService(_rides, Substitute.For<IRatingRepository>(), _requests, _users,
                Substitute.For<IRatingService>(), _offlinePassengers, _notifications, _alerts, _waitlist,
                Substitute.For<IWaitlistRepository>(), _cities, _clock);

            _users.GetByIdAsync(_driverId).Returns(new User { Id = _driverId, Name = "Marko", EmailConfirmed = true });
            _cities.GetByIdAsync(1).Returns(new City { Id = 1, Name = "Skopje" });
            _cities.GetByIdAsync(2).Returns(new City { Id = 2, Name = "Ohrid" });
        }

        // the people a notification went to, in any order
        private static IEnumerable<Guid> Recipients(params Guid[] expected) =>
            Arg.Is<IEnumerable<Guid>>(ids => ids.ToHashSet().SetEquals(expected));

        // makes the repository "contain" this ride
        private Ride Stored(Ride ride)
        {
            _rides.GetByIdAsync(ride.Id).Returns(ride);
            return ride;
        }

        // ================================================================== creating

        private static CreateRideRequest NewRide() => new()
        {
            FromCityId = 1,
            ToCityId = 2,
            DepartureTime = DateTime.UtcNow.AddDays(2),
            AvailableSeats = 3,
            PricePerSeat = 450,
            CarMake = "Volkswagen",
            CarModel = "Golf",
            CarYear = 2019,
            LicensePlate = "sk 1234 ab",
            CarColor = "Gray",
            ExternalPassengers = new List<ExternalPassengerCreateDto> { new() { Name = "  Dimitar ", LastName = "Iliev" } }
        };

        [Fact]
        public async Task A_new_ride_is_saved_unpublished_with_cleaned_up_details()
        {
            var id = await _service.CreateAsync(NewRide(), _driverId);

            await _rides.Received(1).AddAsync(Arg.Is<Ride>(r =>
                r.Id == id &&
                r.DriverId == _driverId &&
                r.Status == RideStatus.Created &&                    // not visible in search until published
                r.LicensePlate == "SK 1234 AB" &&                    // uppercased
                r.ExternalPassengers.Single().Name == "Dimitar"));   // trimmed
        }

        [Fact]
        public async Task A_driver_with_an_unconfirmed_email_cant_create_rides()
        {
            _users.GetByIdAsync(_driverId).Returns(new User { Id = _driverId, EmailConfirmed = false });

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(NewRide(), _driverId));

            Assert.Equal(EmailConfirmation.Required, ex.Message);
            await _rides.DidNotReceive().AddAsync(Arg.Any<Ride>());
        }

        [Fact]
        public async Task Both_cities_must_exist()
        {
            var request = NewRide();
            request.ToCityId = 999;

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(request, _driverId));
            Assert.Equal("Please choose both cities from the list", ex.Message);
        }

        [Fact]
        public async Task From_and_to_must_be_different_cities()
        {
            var request = NewRide();
            request.ToCityId = 1;

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(request, _driverId));
            Assert.Equal("From and To cities must be different", ex.Message);
        }

        [Fact]
        public async Task Invalid_details_are_refused_before_saving()
        {
            var request = NewRide();
            request.AvailableSeats = 0;

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(request, _driverId));

            Assert.Equal("Seats must be between 1 and 8", ex.Message);
            await _rides.DidNotReceive().AddAsync(Arg.Any<Ride>());
        }

        [Fact]
        public async Task At_most_7_offline_passengers()
        {
            var request = NewRide();
            request.ExternalPassengers = Enumerable.Range(0, 8).Select(_ => new ExternalPassengerCreateDto { Name = "Ana", LastName = "Petrova" }).ToList();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(request, _driverId));
            Assert.Equal("You can add at most 7 offline passengers", ex.Message);
        }

        // ================================================================== publishing

        [Fact]
        public async Task Publishing_makes_the_ride_active_and_tells_people_with_a_matching_alert()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Created().Build());

            await _service.ActivateAsync(ride.Id, _driverId);

            Assert.Equal(RideStatus.Active, ride.Status);
            await _rides.Received(1).UpdateAsync(ride);
            await _alerts.Received(1).NotifyMatchesAsync(ride);
        }

        [Fact]
        public async Task Only_the_driver_can_publish()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Created().Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ActivateAsync(ride.Id, _ana));

            Assert.Equal("Only driver can activate ride", ex.Message);
            await _alerts.DidNotReceive().NotifyMatchesAsync(Arg.Any<Ride>());
        }

        [Fact]
        public async Task An_active_ride_cant_be_published_again()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active().Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ActivateAsync(ride.Id, _driverId));
            Assert.Equal("Ride cannot be activated", ex.Message);
        }

        // ================================================================== free seats

        [Fact]
        public async Task More_free_seats_notify_the_waiting_list()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active().WithSeats(1).Build());

            await _service.UpdateSeatsAsync(ride.Id, 3, _driverId);

            await _rides.Received(1).SetAvailableSeatsAsync(ride.Id, 3);
            await _waitlist.Received(1).NotifySeatFreedAsync(ride.Id);
        }

        [Fact]
        public async Task Fewer_free_seats_dont_notify_anyone()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active().WithSeats(3).Build());

            await _service.UpdateSeatsAsync(ride.Id, 0, _driverId);   // 0 = full

            await _rides.Received(1).SetAvailableSeatsAsync(ride.Id, 0);
            await _waitlist.DidNotReceive().NotifySeatFreedAsync(Arg.Any<Guid>());
        }

        [Fact]
        public async Task Negative_free_seats_are_refused()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active().Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateSeatsAsync(ride.Id, -1, _driverId));

            Assert.Equal("Free seats must be between 0 and 8", ex.Message);
            await _rides.DidNotReceive().SetAvailableSeatsAsync(Arg.Any<Guid>(), Arg.Any<int>());
        }

        [Theory]
        [InlineData(RideStatus.Completed)]
        [InlineData(RideStatus.Cancelled)]
        public async Task Seats_of_a_finished_ride_cant_change(RideStatus status)
        {
            var ride = Stored(ARide().DrivenBy(_driverId).WithStatus(status).Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateSeatsAsync(ride.Id, 2, _driverId));
            Assert.Equal("Cannot edit seats for this ride", ex.Message);
        }

        [Fact]
        public async Task Only_the_driver_can_change_seats()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active().Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateSeatsAsync(ride.Id, 2, _ana));
            Assert.Equal("Only driver can edit seats", ex.Message);
        }

        // ================================================================== editing

        [Fact]
        public async Task Editing_syncs_the_offline_passengers()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active().Build());
            var kept = new ExternalPassenger { Id = Guid.NewGuid(), RideId = ride.Id, Name = "Dimitar", LastName = "Iliev" };
            var removed = new ExternalPassenger { Id = Guid.NewGuid(), RideId = ride.Id, Name = "Elena", LastName = "Ristova" };
            _offlinePassengers.GetByRideIdAsync(ride.Id).Returns(new List<ExternalPassenger> { kept, removed });

            await _service.UpdateDriverRideAsync(ride.Id, _driverId, new DriverUpdateRideRequest
            {
                PricePerSeat = 500, CarMake = "Toyota", CarModel = "Yaris", CarYear = 2021, LicensePlate = "SK 5555 CD", CarColor = "White",
                ExternalPassengers = new List<UpdateExternalPassengerDto>
                {
                    new() { Id = kept.Id, Name = "Dimitar", LastName = "Ilievski" },   // changed
                    new() { Id = null, Name = "Goran", LastName = "Nikolov" }          // new
                }
            });

            Assert.Equal(500, ride.PricePerSeat);
            Assert.Equal("Ilievski", kept.LastName);
            await _offlinePassengers.Received(1).DeleteAsync(removed);
            await _offlinePassengers.Received(1).UpdateAsync(kept);
            await _offlinePassengers.Received(1).AddAsync(Arg.Is<ExternalPassenger>(p => p.Name == "Goran" && p.RideId == ride.Id));
            await _rides.Received(1).UpdateAsync(ride);
        }

        [Fact]
        public async Task A_cancelled_ride_cant_be_edited()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Cancelled().Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
                _service.UpdateDriverRideAsync(ride.Id, _driverId, new DriverUpdateRideRequest()));
            Assert.Equal("Cannot edit this ride", ex.Message);
        }

        // ================================================================== completing and cancelling

        private void RequestsOn(Ride ride) => _requests.GetByRideIdAsync(ride.Id).Returns(ride.RideRequests.ToList());

        [Fact]
        public async Task Completing_asks_only_accepted_passengers_to_rate()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active()
                .WithAcceptedPassenger(_ana).WithPendingRequest(_bojan).WithRejectedRequest(_cveta).Build());
            RequestsOn(ride);

            await _service.CompleteAsync(ride.Id, _driverId);

            Assert.Equal(RideStatus.Completed, ride.Status);
            await _notifications.Received(1).NotifyAsync(Recipients(_ana), NotificationTypes.RideCompleted,
                "Your ride Skopje → Ohrid is complete. Rate your driver!", "/rate-rides", ride.Id);
        }

        [Fact]
        public async Task Only_active_rides_can_be_completed()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Created().Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CompleteAsync(ride.Id, _driverId));
            Assert.Equal("Only active rides can be completed", ex.Message);
        }

        [Fact]
        public async Task Cancelling_tells_the_waiting_list_and_accepted_and_pending_passengers()
        {
            var ride = Stored(ARide().DrivenBy(_driverId).Active()
                .WithAcceptedPassenger(_ana).WithPendingRequest(_bojan).WithRejectedRequest(_cveta).Build());
            RequestsOn(ride);

            await _service.CancelAsync(ride.Id, _driverId);

            Assert.Equal(RideStatus.Cancelled, ride.Status);
            await _waitlist.Received(1).NotifyRideCancelledAsync(ride, Arg.Any<bool>());
            await _notifications.Received(1).NotifyAsync(Recipients(_ana, _bojan), NotificationTypes.RideCancelled,
                "The ride Skopje → Ohrid was cancelled by the driver", "/", ride.Id);
        }

        [Fact]
        public async Task A_completed_or_already_cancelled_ride_cant_be_cancelled()
        {
            var completed = Stored(ARide().DrivenBy(_driverId).Completed().Build());
            var cancelled = Stored(ARide().DrivenBy(_driverId).Cancelled().Build());

            Assert.Equal("Completed ride cannot be cancelled",
                (await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelAsync(completed.Id, _driverId))).Message);
            Assert.Equal("Ride already cancelled",
                (await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelAsync(cancelled.Id, _driverId))).Message);
        }

        // ================================================================== background job: auto-finish

        private void DepartedRides(params Ride[] rides)
        {
            _rides.GetUnfinishedDepartedBeforeAsync(Arg.Any<DateTime>()).Returns(rides.ToList());
            _rides.TryChangeStatusAsync(Arg.Any<Guid>(), Arg.Any<RideStatus>(), Arg.Any<RideStatus>()).Returns(true);
        }

        [Fact]
        public async Task Auto_finish_looks_at_rides_that_departed_more_than_6_hours_ago()
        {
            DepartedRides();

            await _service.FinishDepartedRidesAsync(TimeSpan.FromHours(6));

            // with the fake clock at 12:00, the cut-off is exactly 06:00
            await _rides.Received(1).GetUnfinishedDepartedBeforeAsync(Now.AddHours(-6));
        }

        [Fact]
        public async Task A_departed_ride_with_passengers_is_completed_and_everyone_is_asked_to_rate()
        {
            var ride = ARide().DrivenBy(_driverId).Active().WithAcceptedPassenger(_ana).Build();
            DepartedRides(ride);

            var changed = await _service.FinishDepartedRidesAsync(TimeSpan.FromHours(6));

            Assert.Equal(1, changed);
            await _rides.Received(1).TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Completed);
            await _notifications.Received(1).NotifyAsync(Recipients(_ana), NotificationTypes.RideCompleted,
                Arg.Any<string>(), "/rate-rides", ride.Id);
            await _notifications.Received(1).NotifyAsync(Recipients(_driverId), NotificationTypes.RideAutoCompleted,
                "Your ride Skopje → Ohrid was marked complete automatically. Rate your passengers!", "/rate-rides", ride.Id);
        }

        [Fact]
        public async Task A_ride_with_only_offline_passengers_still_counts_as_completed()
        {
            var ride = ARide().DrivenBy(_driverId).Active().WithOfflinePassenger().Build();
            DepartedRides(ride);

            await _service.FinishDepartedRidesAsync(TimeSpan.FromHours(6));

            await _rides.Received(1).TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Completed);
            await _notifications.Received(1).NotifyAsync(Recipients(_driverId), NotificationTypes.RideAutoCompleted,
                "Your ride Skopje → Ohrid was marked complete automatically.", "/my-rides", ride.Id);
        }

        [Fact]
        public async Task A_ride_nobody_joined_is_cancelled_and_pending_requesters_hear_it_expired()
        {
            var ride = ARide().DrivenBy(_driverId).Active().WithPendingRequest(_bojan).Build();
            DepartedRides(ride);

            await _service.FinishDepartedRidesAsync(TimeSpan.FromHours(6));

            await _rides.Received(1).TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Cancelled);
            await _notifications.Received(1).NotifyAsync(Recipients(_bojan), NotificationTypes.RideCancelled,
                "The ride Skopje → Ohrid expired before your request was accepted", "/", ride.Id);
            await _notifications.Received(1).NotifyAsync(Recipients(_driverId), NotificationTypes.RideAutoCancelled,
                "Your ride Skopje → Ohrid was cancelled automatically because no passengers joined", "/my-rides", ride.Id);
        }

        [Fact]
        public async Task A_ride_that_was_never_published_is_cancelled()
        {
            var ride = ARide().DrivenBy(_driverId).Created().Build();
            DepartedRides(ride);

            await _service.FinishDepartedRidesAsync(TimeSpan.FromHours(6));

            await _notifications.Received(1).NotifyAsync(Recipients(_driverId), NotificationTypes.RideAutoCancelled,
                "Your ride Skopje → Ohrid was cancelled automatically because it was never published", "/my-rides", ride.Id);
        }

        [Fact]
        public async Task A_ride_the_driver_changed_meanwhile_is_skipped()
        {
            var ride = ARide().DrivenBy(_driverId).Active().WithAcceptedPassenger(_ana).Build();
            DepartedRides(ride);
            _rides.TryChangeStatusAsync(ride.Id, Arg.Any<RideStatus>(), Arg.Any<RideStatus>()).Returns(false);

            var changed = await _service.FinishDepartedRidesAsync(TimeSpan.FromHours(6));

            Assert.Equal(0, changed);
            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        // ================================================================== background job: reminders

        [Fact]
        public async Task Reminders_go_to_the_driver_and_accepted_passengers_with_the_local_time()
        {
            // 13:00 UTC = 14:00 in North Macedonia (winter time, UTC+1)
            var ride = ARide().DrivenBy(_driverId).Active().Departing(Now.AddHours(1))
                .WithAcceptedPassenger(_ana).WithPendingRequest(_bojan).Build();
            _rides.GetActiveDepartingBetweenAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns(new List<Ride> { ride });
            _notifications.NotifyOnceAsync(default!, default!, default!, default, default).ReturnsForAnyArgs(1);

            var sent = await _service.SendDepartureRemindersAsync(TimeSpan.FromHours(2));

            Assert.Equal(2, sent);
            await _rides.Received(1).GetActiveDepartingBetweenAsync(Now, Now.AddHours(2));
            const string message = "Reminder: your ride Skopje → Ohrid leaves at 14:00";
            await _notifications.Received(1).NotifyOnceAsync(Recipients(_driverId), NotificationTypes.RideReminder, message, "/my-rides", ride.Id);
            await _notifications.Received(1).NotifyOnceAsync(Recipients(_ana), NotificationTypes.RideReminder, message, "/upcoming-rides", ride.Id);
        }
    }
}
