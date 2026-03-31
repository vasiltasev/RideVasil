using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace RideVasil.Repositories.Implemetations
{
    public class ExternalPassengerRepository : IExternalPassengerRepository
    {
        private readonly AppDbContext _context;

        public ExternalPassengerRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<ExternalPassenger>> GetByRideIdAsync(Guid rideId)
        {
            return await _context.ExternalPassengers
                .Where(x => x.RideId == rideId)
                .ToListAsync();
        }

        public async Task AddAsync(ExternalPassenger passenger)
        {
            await _context.ExternalPassengers.AddAsync(passenger);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(ExternalPassenger passenger)
        {
            _context.ExternalPassengers.Remove(passenger);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(ExternalPassenger passenger)
        {
            _context.ExternalPassengers.Update(passenger);
            await _context.SaveChangesAsync();
        }
    }
}
