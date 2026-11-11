using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Domain.Models
{
    public class RideMessage
    {
        public Guid Id { get; set; }

        public Guid RideId { get; set; }

        public Guid SenderId { get; set; }

        public string Text { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public Ride Ride { get; set; } = null!;

        public User Sender { get; set; } = null!;
    }
}
