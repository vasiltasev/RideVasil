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

    [HttpPost]
    public async Task<IActionResult> SendMessage(Guid rideId, SendMessageRequest request)
    {
        var userId = GetUserId();

        await _service.SendMessage(rideId, userId, request.Text);

        return Ok();
    }
}