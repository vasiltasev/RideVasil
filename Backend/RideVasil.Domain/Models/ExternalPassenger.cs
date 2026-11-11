using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Domain.Models
{
    public class ExternalPassenger
    {
        public Guid Id { get; set; }

        public Guid RideId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public Ride Ride { get; set; } = null!;
    }
}
