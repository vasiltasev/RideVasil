using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Domain.Models
{
    public class Rating
    {
        public Guid Id { get; set; }

        public Guid RideId { get; set; }

        public Guid FromUserId { get; set; }

        public Guid ToUserId { get; set; }

        public int Score { get; set; }

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
