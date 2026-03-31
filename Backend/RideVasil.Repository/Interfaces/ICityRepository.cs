using System;
using System.Collections.Generic;
using System.Text;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface ICityRepository
    {
        Task<List<City>> GetAllAsync();
        Task<City?> GetByIdAsync(int id);

        Task<List<City>> SearchCitiesAsync(string query);
    }
}
