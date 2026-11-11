using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implemetations
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;
        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            var normalized = email.Trim().ToLower();
            return await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
        }

        public async Task<User?> GetByIdAsync(Guid id)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task UpdateAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task<List<User>> GetActiveAdminsAsync()
        {
            return await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == RideVasil.Domain.Enums.UserRole.Admin && !u.IsDeleted)
                .OrderBy(u => u.CreatedAt)
                .ThenBy(u => u.Id)
                .ToListAsync();
        }

        public async Task<int> CountActiveAdminsAsync()
        {
            return await _context.Users.CountAsync(u => u.Role == RideVasil.Domain.Enums.UserRole.Admin && !u.IsDeleted);
        }
    }
}
