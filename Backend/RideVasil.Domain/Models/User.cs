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
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? ProfilePictureUrl { get; set; }

        public ICollection<RideMessage> SentMessages { get; set; } = new List<RideMessage>();

        public Gender Gender { get; set; }

        public DateTime DateOfBirth { get; set; }

        // true after the user clicked the link in the "Confirm your email" message.
        // Unconfirmed users can log in and browse, but can't create rides or request seats.
        public bool EmailConfirmed { get; set; }

        public DateTime? EmailConfirmedAt { get; set; }

        // normal user or the admin account (admins only manage the app)
        public UserRole Role { get; set; } = UserRole.User;

        // set by an admin: the user can't log in and their rides are hidden from search
        public bool IsSuspended { get; set; }

        public DateTime? SuspendedAt { get; set; }

        // end of a temporary suspension (null = until an admin lifts it); lifted automatically after this time
        public DateTime? SuspendedUntil { get; set; }

        // account closed by an admin: personal data was removed ("Deleted user"),
        // rides / messages / ratings stay so other people's history stays intact
        public bool IsDeleted { get; set; }

        public DateTime? DeletedAt { get; set; }

    }
}
