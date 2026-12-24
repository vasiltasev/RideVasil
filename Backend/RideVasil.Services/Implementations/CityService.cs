using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs;
using RideVasil.Services.DTOs.Cities;
using RideVasil.Services.Interfaces;
using RideVasil.Services.Localization;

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
            // the database has the Latin names; "Ско" is looked up in the Macedonian ones
            var cities = query.Any(c => c is >= '\u0400' and <= '\u04FF')
                ? await SearchCyrillicAsync(query.Trim())
                : await _cityRepository.SearchCitiesAsync(query);

            return cities.Select(c => new CityResponse
            {
                Id = c.Id,
                Name = c.Name
            }).ToList();
        }

        private async Task<List<City>> SearchCyrillicAsync(string query)
        {
            var names = MacedonianTexts.Cities
                .Where(c => c.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Key)
                .ToHashSet();

            return (await _cityRepository.GetAllAsync())
                .Where(c => names.Contains(c.Name))
                .OrderBy(c => c.Name)
                .Take(10)
                .ToList();
        }
    }
}