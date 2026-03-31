using RideVasil.Services.DTOs.Messages;

public interface IRideMessageService
{
    Task<List<MessageResponse>> GetMessages(Guid rideId, Guid userId);

    Task SendMessage(Guid rideId, Guid userId, string text);
}