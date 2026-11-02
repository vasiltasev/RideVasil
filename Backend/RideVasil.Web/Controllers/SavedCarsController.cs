using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    // Profile -> My cars (only the owner can see or change their cars)
    [ApiController]
    [Route("api/cars")]
    [Authorize]
    public class SavedCarsController : ControllerBase
    {
        private readonly ISavedCarService _carService;

        public SavedCarsController(ISavedCarService carService)
        {
            _carService = carService;
        }

        private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        [HttpGet]
        public async Task<IActionResult> GetMine() => Ok(await _carService.GetMineAsync(UserId));

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SavedCarRequest request)
            => Ok(await _carService.CreateAsync(UserId, request));

        [HttpPut("{carId:guid}")]
        public async Task<IActionResult> Update(Guid carId, [FromBody] SavedCarRequest request)
            => Ok(await _carService.UpdateAsync(UserId, carId, request));

        [HttpDelete("{carId:guid}")]
        public async Task<IActionResult> Delete(Guid carId)
        {
            await _carService.DeleteAsync(UserId, carId);
            return NoContent();
        }

        [HttpPost("{carId:guid}/default")]
        public async Task<IActionResult> SetDefault(Guid carId)
        {
            await _carService.SetDefaultAsync(UserId, carId);
            return NoContent();
        }
    }
}
