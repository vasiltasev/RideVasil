using RideVasil.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Domain.Models
{
    public class RideRequest
    {
        public Guid Id { get; set; }

        public Guid RideId { get; set; }

        public Guid PassengerId { get; set; }

        public Ride Ride { get; set; }
        public User Passenger { get; set; }

        public RideRequestStatus Status { get; set; } = RideRequestStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
