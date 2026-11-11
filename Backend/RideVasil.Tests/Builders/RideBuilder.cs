using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;

namespace RideVasil.Tests.Builders
{
    // TEST DATA BUILDER: builds a Ride in any state with readable, chainable calls, e.g.
    //
    //   var ride = RideBuilder.ARide().DrivenBy(driverId).Active().WithSeats(0).WithAcceptedPassenger(anaId).Build();
    //
    // Everything not mentioned gets a sensible default (Skopje -> Ohrid, 3 seats, departing tomorrow),
    // so each test only states what it is about.
    public class RideBuilder
    {
        private readonly Ride _ride = new()
        {
            Id = Guid.NewGuid(),
            DriverId = Guid.NewGuid(),
            Driver = new User { Name = "Marko", LastName = "Driver" },
            FromCity = new City { Id = 1, Name = "Skopje" },
            ToCity = new City { Id = 2, Name = "Ohrid" },
            FromCityId = 1,
            ToCityId = 2,
            DepartureTime = DateTime.UtcNow.AddDays(1),
            PricePerSeat = 450,
            AvailableSeats = 3,
            Status = RideStatus.Created,
            CarMake = "Volkswagen",
            CarModel = "Golf",
            CarYear = 2019,
            LicensePlate = "SK 1234 AB",
            CarColor = "Gray",
            Messages = new List<RideMessage>()   // the model leaves it null unless the database loads it
        };

        public static RideBuilder ARide() => new();

        public RideBuilder DrivenBy(Guid driverId)
        {
            _ride.DriverId = driverId;
            return this;
        }

        public RideBuilder Created() => WithStatus(RideStatus.Created);
        public RideBuilder Active() => WithStatus(RideStatus.Active);
        public RideBuilder Completed() => WithStatus(RideStatus.Completed);
        public RideBuilder Cancelled() => WithStatus(RideStatus.Cancelled);

        public RideBuilder WithStatus(RideStatus status)
        {
            _ride.Status = status;
            return this;
        }

        public RideBuilder WithSeats(int freeSeats)
        {
            _ride.AvailableSeats = freeSeats;
            return this;
        }

        public RideBuilder Departing(DateTime departureUtc)
        {
            _ride.DepartureTime = departureUtc;
            return this;
        }

        public RideBuilder WithAcceptedPassenger(Guid passengerId) => WithRequest(passengerId, RideRequestStatus.Accepted);
        public RideBuilder WithPendingRequest(Guid passengerId) => WithRequest(passengerId, RideRequestStatus.Pending);
        public RideBuilder WithRejectedRequest(Guid passengerId) => WithRequest(passengerId, RideRequestStatus.Rejected);

        public RideBuilder WithRequest(Guid passengerId, RideRequestStatus status)
        {
            _ride.RideRequests.Add(new RideRequest
            {
                Id = Guid.NewGuid(),
                RideId = _ride.Id,
                PassengerId = passengerId,
                Status = status
            });
            return this;
        }

        public RideBuilder WithOfflinePassenger(string name = "Dimitar", string lastName = "Iliev")
        {
            _ride.ExternalPassengers.Add(new ExternalPassenger { Id = Guid.NewGuid(), RideId = _ride.Id, Name = name, LastName = lastName });
            return this;
        }

        public RideBuilder WithMessage(User sender, string text, DateTime createdAt)
        {
            _ride.Messages.Add(new RideMessage { Id = Guid.NewGuid(), RideId = _ride.Id, SenderId = sender.Id, Sender = sender, Text = text, CreatedAt = createdAt });
            return this;
        }

        public RideBuilder WithDriverNamed(string name, string lastName)
        {
            _ride.Driver = new User { Id = _ride.DriverId, Name = name, LastName = lastName, Email = $"{name.ToLowerInvariant()}@example.com" };
            return this;
        }

        public Ride Build() => _ride;
    }
}
