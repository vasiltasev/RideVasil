using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    [ApiController]
    [Route("api/cities")]
    public class CitiesController : ControllerBase
    {
        private readonly ICityService _cityService;

        public CitiesController(ICityService cityService)
        {
            _cityService = cityService;
        }

        [HttpGet("search")]
        public async Task<IActionResult> SearchCities([FromQuery] string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return Ok(new List<object>());

            var cities = await _cityService.SearchCitiesAsync(query);

            return Ok(cities);
        }
    }
}