using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.DTOs.RideRequests;
using RideVasil.Services.Interfaces;
using System.Security.Claims;

namespace RideVasil.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RideRequestsController : ControllerBase
    {
        private readonly IRideRequestService _rideRequestService;

        public RideRequestsController(IRideRequestService rideRequestService)
        {
            _rideRequestService = rideRequestService;
        }

        // POST: api/riderequests/request
        [Authorize]
        [HttpPost("request")]
        public async Task<IActionResult> RequestSeat([FromBody] RequestSeatRequest request)
        {
            var userId = Guid.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideRequestService.RequestSeatAsync(request.RideId, userId);

            return Ok("Seat requested successfully");
        }

        // POST: api/riderequests/accept
        [Authorize]
        [HttpPost("accept")]
        public async Task<IActionResult> Accept([FromBody] RespondRideRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideRequestService.AcceptAsync(request.RideRequestId, userId);

            return Ok("Ride request accepted");
        }

        [Authorize]
        [HttpPost("{rideRequestId}/cancel")]
        public async Task<IActionResult> Cancel(Guid rideRequestId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideRequestService.CancelByPassengerAsync(rideRequestId, userId);

            return Ok("Ride request cancelled");
        }

        [Authorize]
        [HttpPost("{rideId}/leave")]
        public async Task<IActionResult> LeaveRide(Guid rideId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideRequestService.LeaveRideAsync(rideId, userId);

            return Ok("Left ride successfully");
        }

        [HttpGet("my")]
        public async Task<ActionResult<List<RideRequestResponse>>> GetMyRequests()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
                return Unauthorized();

            var userId = Guid.Parse(userIdClaim.Value);

            var requests = await _rideRequestService.GetMyRequestsAsync(userId);

            return Ok(requests);
        }

        [Authorize]
        [HttpGet("ride/{rideId}")]
        public async Task<ActionResult<List<RideRequestResponse>>> GetForRide(Guid rideId)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var requests = await _rideRequestService.GetRequestsForRideAsync(rideId, userId);

            return Ok(requests);
        }


       


        [HttpGet("driver")]
        public async Task<ActionResult<List<RideRequestResponse>>> GetDriverRequests()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
                return Unauthorized();

            var driverId = Guid.Parse(userIdClaim.Value);

            var requests = await _rideRequestService.GetDriverRequestsAsync(driverId);

            return Ok(requests);
        }


        [Authorize]
        [HttpPost("{rideRequestId}/driver-cancel")]
        public async Task<IActionResult> CancelByDriver(Guid rideRequestId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideRequestService.CancelByDriverAsync(rideRequestId, userId);

            return Ok("Passenger removed from ride");
        }


        [Authorize]
        [HttpPost("{rideRequestId}/kick")]
        public async Task<IActionResult> KickPassenger(Guid rideRequestId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideRequestService.CancelByDriverAsync(rideRequestId, userId);

            return Ok("Passenger kicked from ride");
        }


        // POST: api/riderequests/reject
        [Authorize]
        [HttpPost("reject")]
        public async Task<IActionResult> Reject([FromBody] RespondRideRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideRequestService.RejectAsync(request.RideRequestId, userId);

            return Ok("Ride request rejected");
        }

    }
}

