using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs;
using RideVasil.Services.DTOs.Cities;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services
{
    public class CityService : ICityService
    {
        private readonly ICityRepository _cityRepository;

        public CityService(ICityRepository cityRepository)
        {
            _cityRepository = cityRepository;
        }

        public async Task<List<CityResponse>> SearchCitiesAsync(string query)
        {
            var cities = await _cityRepository.SearchCitiesAsync(query);

            return cities.Select(c => new CityResponse
            {
                Id = c.Id,
                Name = c.Name
            }).ToList();
        }
    }
}