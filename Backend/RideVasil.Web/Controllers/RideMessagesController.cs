using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using RideVasil.Services.DTOs.Messages;
using RideVasil.Services.Interfaces;

[ApiController]
[Route("api/rides/{rideId}/messages")]
[Authorize]
public class RideMessagesController : ControllerBase
{
    private readonly IRideMessageService _service;

    public RideMessagesController(IRideMessageService service)
    {
        _service = service;
    }

    private Guid GetUserId()
    {
        return Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    }

    [HttpGet]
    public async Task<IActionResult> GetMessages(Guid rideId)
    {
        var userId = GetUserId();

        var messages = await _service.GetMessages(rideId, userId);

        return Ok(messages);
    }

    // POST api/rides/{rideId}/messages/read - the user has seen this chat
    [HttpPost("read")]
    public async Task<IActionResult> MarkRead(Guid rideId)
    {
        await _service.MarkRead(rideId, GetUserId());

        return NoContent();
    }

    // GET api/rides/messages/unread - unread counts per ride, for the navbar and chat badges
    [HttpGet("/api/rides/messages/unread")]
    public async Task<IActionResult> GetUnreadCounts()
    {
        var counts = await _service.GetUnreadCounts(GetUserId());

        return Ok(counts);
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage(Guid rideId, SendMessageRequest request)
    {
        var userId = GetUserId();

        var message = await _service.SendMessage(rideId, userId, request.Text);

        return Ok(message);
    }
}