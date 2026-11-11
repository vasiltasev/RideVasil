using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.DTOs.Rides;
using RideVasil.Services.Interfaces;
using System.Security.Claims;


namespace RideVasil.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RidesController : ControllerBase
    {
        private readonly IRideService _rideService;

        public RidesController(IRideService rideService)
        {
            _rideService = rideService;
        }

        // POST: api/rides/create
        [Authorize]
        [HttpPost("create")]
        public async Task<ActionResult<Guid>> Create([FromBody] CreateRideRequest request)
        {
            var driverId = Guid.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rideId = await _rideService.CreateAsync(request, driverId);

            return Ok(rideId);
        }

        [Authorize]
        [HttpPost("{rideId}/activate")]
        public async Task<IActionResult> Activate(Guid rideId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideService.ActivateAsync(rideId, userId);

            return Ok("Ride activated");
        }


        [Authorize]
        [HttpPost("{rideId}/complete")]
        public async Task<IActionResult> Complete(Guid rideId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideService.CompleteAsync(rideId, userId);

            return Ok("Ride completed");
        }


        [Authorize]
        [HttpPost("{rideId}/cancel")]
        public async Task<IActionResult> Cancel(Guid rideId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideService.CancelAsync(rideId, userId);

            return Ok("Ride cancelled");
        }


        private Guid GetUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (claim == null)
                throw new UnauthorizedAccessException("Invalid token");

            return Guid.Parse(claim.Value);
        }


        [HttpPatch("{rideId}/seats")]
        public async Task<IActionResult> UpdateSeats(Guid rideId, [FromBody] UpdateSeatsRequest request)
        {
            var userId = GetUserId(); // your existing helper

            await _rideService.UpdateSeatsAsync(rideId, request.AvailableSeats, userId);

            return NoContent();
        }

        [HttpGet("{rideId}/participants-to-rate")]
        public async Task<IActionResult> GetParticipantsToRate(Guid rideId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var result = await _rideService.GetRideParticipantsToRateAsync(rideId, userId);

            return Ok(result);
        }



        // GET: api/rides/search
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] RideSearchRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rides = await _rideService.SearchAsync(request, userId);

            return Ok(rides);
        }

        [HttpGet("{rideId}/participants")]
        public async Task<IActionResult> GetParticipants(Guid rideId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var participants = await _rideService.GetRideParticipantsAsync(rideId, userId);

            return Ok(participants);
        }

        [Authorize]
        [HttpGet("my")]
        public async Task<ActionResult<List<RideResponse>>> GetMyRides()
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var rides = await _rideService.GetByDriverAsync(userId);

            return Ok(rides);
        }

        [Authorize]
        [HttpGet("completed-user-rides")]
        public async Task<IActionResult> GetCompletedUserRides()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rides = await _rideService.GetCompletedRidesForUserAsync(userId);

            return Ok(rides);
        }

        [HttpPut("{rideId}/driver-update")]
        public async Task<IActionResult> UpdateDriverRide(Guid rideId, [FromBody] DriverUpdateRideRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _rideService.UpdateDriverRideAsync(rideId, userId, request);

            return Ok();
        }

        [HttpGet("past")]
        public async Task<IActionResult> GetPastRides()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rides = await _rideService.GetPastRidesAsync(userId);

            return Ok(rides);
        }

        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcoming()
        {
            var userId = Guid.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rides = await _rideService
                .GetUpcomingPassengerRidesAsync(userId);

            return Ok(rides);
        }



        // GET: api/rides/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var userId = Guid.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var ride = await _rideService.GetByIdAsync(id, userId);

            return Ok(ride);
        }
    }
}
