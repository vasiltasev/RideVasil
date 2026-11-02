using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.DTOs.RideAlerts;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    // The current user's saved searches ("notify me about new rides")
    [ApiController]
    [Route("api/ride-alerts")]
    [Authorize]
    public class RideAlertsController : ControllerBase
    {
        private readonly IRideAlertService _alertService;

        public RideAlertsController(IRideAlertService alertService)
        {
            _alertService = alertService;
        }

        private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        [HttpGet]
        public async Task<IActionResult> GetMine() => Ok(await _alertService.GetMineAsync(UserId));

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRideAlertRequest request)
            => Ok(await _alertService.CreateAsync(UserId, request));

        [HttpDelete("{alertId:guid}")]
        public async Task<IActionResult> Delete(Guid alertId)
        {
            await _alertService.DeleteAsync(UserId, alertId);
            return NoContent();
        }
    }
}
