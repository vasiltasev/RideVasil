using RideVasil.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Domain.Models
{
    public class Ride
    {
        public Guid Id { get; set; }

        public Guid DriverId { get; set; }
        public User Driver { get; set; } = null!;

        public int FromCityId { get; set; }

        public int ToCityId { get; set; }

        public City FromCity { get; set; } = null!;
        public City ToCity { get; set; } = null!;

        public DateTime DepartureTime { get; set; }

        public decimal PricePerSeat { get; set; }

        public int AvailableSeats { get; set; }

        public string? Notes { get; set; }

        public RideStatus Status { get; set; } = RideStatus.Created;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<RideRequest> RideRequests { get; set; } = new List<RideRequest>();

        public ICollection<RideMessage> Messages { get; set; } = new List<RideMessage>();
        public string? CarMake { get; set; }

        public string? CarModel { get; set; }

        public int CarYear { get; set; }

        public string? LicensePlate { get; set; }

        public string? CarColor { get; set; }

        public ICollection<ExternalPassenger> ExternalPassengers { get; set; } = new List<ExternalPassenger>();
    }
}
