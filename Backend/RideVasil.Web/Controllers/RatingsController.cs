using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.DTOs.Ratings;
using RideVasil.Services.Interfaces;
using System.Security.Claims;

namespace RideVasil.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RatingsController : ControllerBase
{
    private readonly IRatingService _ratingService;

    public RatingsController(IRatingService ratingService)
    {
        _ratingService = ratingService;
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRatingRequest request)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        await _ratingService.CreateAsync(request, userId);

        return Ok("Rating submitted");
    }


    [HttpGet("user/{userId}")]
    public async Task<ActionResult<List<RatingResponse>>> GetForUser(Guid userId)
    {
        var ratings = await _ratingService.GetForUserAsync(userId);
        return Ok(ratings);
    }
   
    
    [HttpGet("user/{userId}/average")]
    public async Task<ActionResult<double>> GetAverage(Guid userId)
    {
        var average = await _ratingService.GetAverageForUserAsync(userId);
        return Ok(average);
    }

}
