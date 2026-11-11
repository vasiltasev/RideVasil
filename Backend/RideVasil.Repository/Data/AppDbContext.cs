using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Ride> Rides { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<RideRequest> RideRequests { get; set; }
        public DbSet<Rating> Ratings { get; set; }

        public DbSet<RideMessage> RideMessages { get; set; }

        public DbSet<ExternalPassenger> ExternalPassengers { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<RideChatRead> RideChatReads { get; set; }

        public DbSet<RefreshToken> RefreshTokens { get; set; }

        public DbSet<EmailToken> EmailTokens { get; set; }

        public DbSet<AdminAuditLog> AdminAuditLogs { get; set; }

        public DbSet<UserReport> UserReports { get; set; }

        public DbSet<UserBlock> UserBlocks { get; set; }

        public DbSet<RideAlert> RideAlerts { get; set; }

        public DbSet<WaitlistEntry> WaitlistEntries { get; set; }

        public DbSet<SavedCar> SavedCars { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Notification>(n =>
            {
                n.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                n.Property(x => x.Type).HasMaxLength(50);
                n.Property(x => x.Message).HasMaxLength(300);
                n.Property(x => x.Link).HasMaxLength(200);

                // the bell asks for "my unread notifications" every few seconds
                n.HasIndex(x => new { x.UserId, x.IsRead });
            });

            modelBuilder.Entity<SavedCar>(c =>
            {
                c.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

                c.Property(x => x.Make).HasMaxLength(30);
                c.Property(x => x.Model).HasMaxLength(30);
                c.Property(x => x.Color).HasMaxLength(20);
                c.Property(x => x.LicensePlate).HasMaxLength(12);

                c.HasIndex(x => x.UserId);

                // at most one default car per user
                c.HasIndex(x => x.UserId, "IX_SavedCars_UserId_Default").IsUnique().HasFilter("\"IsDefault\" = true");
            });

            modelBuilder.Entity<WaitlistEntry>(w =>
            {
                w.HasKey(x => new { x.RideId, x.UserId });

                // deleting a ride (admin) or account removes its waiting list entries
                w.HasOne(x => x.Ride).WithMany().HasForeignKey(x => x.RideId).OnDelete(DeleteBehavior.Cascade);
                w.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

                // "my waiting lists"
                w.HasIndex(x => x.UserId);
            });

            modelBuilder.Entity<RideAlert>(a =>
            {
                a.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                a.HasOne(x => x.FromCity).WithMany().HasForeignKey(x => x.FromCityId).OnDelete(DeleteBehavior.Restrict);
                a.HasOne(x => x.ToCity).WithMany().HasForeignKey(x => x.ToCityId).OnDelete(DeleteBehavior.Restrict);

                // the same alert only once per user ("any date" = NULL counts as one value too)
                a.HasIndex(x => new { x.UserId, x.FromCityId, x.ToCityId, x.Date })
                    .IsUnique()
                    .AreNullsDistinct(false);

                // finding the alerts that match a newly published ride
                a.HasIndex(x => new { x.FromCityId, x.ToCityId });
            });

            modelBuilder.Entity<UserBlock>(b =>
            {
                b.HasKey(x => new { x.BlockerId, x.BlockedId });

                b.HasOne(x => x.Blocker).WithMany().HasForeignKey(x => x.BlockerId).OnDelete(DeleteBehavior.Cascade);
                b.HasOne(x => x.Blocked).WithMany().HasForeignKey(x => x.BlockedId).OnDelete(DeleteBehavior.Cascade);

                // "who blocked me" lookups (blocks work both ways)
                b.HasIndex(x => x.BlockedId);
            });

            modelBuilder.Entity<UserReport>(r =>
            {
                // accounts are never hard-deleted (only anonymized), so reports keep their users
                r.HasOne(x => x.Reporter).WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);
                r.HasOne(x => x.ReportedUser).WithMany().HasForeignKey(x => x.ReportedUserId).OnDelete(DeleteBehavior.Restrict);
                r.HasOne(x => x.ReviewedByAdmin).WithMany().HasForeignKey(x => x.ReviewedByAdminId).OnDelete(DeleteBehavior.Restrict);

                r.Property(x => x.Comment).HasMaxLength(500);
                r.Property(x => x.AdminNote).HasMaxLength(500);

                // one open report per reporter and reported user (blocks double clicks / spam);
                // once it is closed the same person can report again
                r.HasIndex(x => new { x.ReporterId, x.ReportedUserId })
                    .IsUnique()
                    .HasFilter($"\"Status\" = {(int)ReportStatus.Open}");

                // the admin list filters by status and sorts by date
                r.HasIndex(x => new { x.Status, x.CreatedAt });
            });

            modelBuilder.Entity<AdminAuditLog>(a =>
            {
                // admin accounts are never deleted, and the log must not lose its author
                a.HasOne(x => x.Admin)
                    .WithMany()
                    .HasForeignKey(x => x.AdminId)
                    .OnDelete(DeleteBehavior.Restrict);

                a.Property(x => x.Action).HasMaxLength(50);
                a.Property(x => x.TargetType).HasMaxLength(30);
                a.Property(x => x.Details).HasMaxLength(500);

                // the audit page lists the newest entries first
                a.HasIndex(x => x.CreatedAt);
            });

            modelBuilder.Entity<RefreshToken>(t =>
            {
                t.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // SHA-256 as hex
                t.Property(x => x.TokenHash).HasMaxLength(64);
                t.HasIndex(x => x.TokenHash).IsUnique();
            });

            modelBuilder.Entity<EmailToken>(t =>
            {
                t.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // SHA-256 as hex
                t.Property(x => x.TokenHash).HasMaxLength(64);
                t.HasIndex(x => x.TokenHash).IsUnique();

                // "how many links did this user get lately" (resend limit)
                t.HasIndex(x => new { x.UserId, x.Purpose, x.CreatedAt });
            });

            // a passenger can request a seat on a ride only once (also blocks double-click duplicates)
            modelBuilder.Entity<RideRequest>()
                .HasIndex(r => new { r.RideId, r.PassengerId })
                .IsUnique();

            modelBuilder.Entity<RideChatRead>(r =>
            {
                r.HasKey(x => new { x.UserId, x.RideId });

                r.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                r.HasOne(x => x.Ride)
                    .WithMany()
                    .HasForeignKey(x => x.RideId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RideMessage>()
                .HasOne(m => m.Ride)
                .WithMany(r => r.Messages)
                .HasForeignKey(m => m.RideId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RideMessage>()
                .HasOne(m => m.Sender)
                .WithMany(u => u.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Rating>()
                .HasOne<Ride>()
                .WithMany()
                .HasForeignKey(r => r.RideId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Rating>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.FromUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Rating>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.ToUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
