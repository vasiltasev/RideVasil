using RideVasil.Services.DTOs;
using RideVasil.Services.DTOs.Cities;

namespace RideVasil.Services.Interfaces
{
    public interface ICityService
    {
        Task<List<CityResponse>> SearchCitiesAsync(string query);
    }
}