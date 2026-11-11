using System;
using System.Collections.Generic;
using System.Text;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByIdAsync(Guid id);
        Task AddAsync(User user);
        Task UpdateAsync(User user);

        // admin accounts that weren't removed, oldest first
        Task<List<User>> GetActiveAdminsAsync();

        Task<int> CountActiveAdminsAsync();
    }
}
