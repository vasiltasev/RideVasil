using RideVasil.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Repositories.Interfaces
{
    public interface IExternalPassengerRepository
    {
        Task<List<ExternalPassenger>> GetByRideIdAsync(Guid rideId);

        Task AddAsync(ExternalPassenger passenger);

        Task DeleteAsync(ExternalPassenger passenger);

        Task UpdateAsync(ExternalPassenger passenger);
    }
}
