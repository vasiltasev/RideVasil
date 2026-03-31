using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RideVasil.Domain.Enums;

namespace RideVasil.Domain.Models
{
    public class User
    {
        public Guid Id { get; set;  }
        public string Name { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } =  string.Empty;
        public string Phone { get; set; } = string.Empty;
        public decimal AverageRating { get; set; } = 0;
        public int ToatalRatings { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? ProfilePictureUrl { get; set; }

        public ICollection<RideMessage> SentMessages { get; set; }

        public Gender Gender { get; set; }

        public DateTime DateOfBirth { get; set; }

    }
}
