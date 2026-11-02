using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    // Waiting lists for full rides
    [ApiController]
    [Authorize]
    public class WaitlistController : ControllerBase
    {
        private readonly IWaitlistService _waitlistService;

        public WaitlistController(IWaitlistService waitlistService)
        {
            _waitlistService = waitlistService;
        }

        private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // GET api/waitlists - the rides I'm waiting for
        [HttpGet("api/waitlists")]
        public async Task<IActionResult> GetMine() => Ok(await _waitlistService.GetMineAsync(UserId));

        // POST api/rides/{rideId}/waitlist - join (only while the ride is full)
        [HttpPost("api/rides/{rideId:guid}/waitlist")]
        public async Task<IActionResult> Join(Guid rideId) => Ok(await _waitlistService.JoinAsync(UserId, rideId));

        // DELETE api/rides/{rideId}/waitlist - leave
        [HttpDelete("api/rides/{rideId:guid}/waitlist")]
        public async Task<IActionResult> Leave(Guid rideId)
        {
            await _waitlistService.LeaveAsync(UserId, rideId);
            return NoContent();
        }
    }
}
