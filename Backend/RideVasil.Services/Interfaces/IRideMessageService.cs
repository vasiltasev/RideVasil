using RideVasil.Services.DTOs.Messages;

public interface IRideMessageService
{
    Task<List<MessageResponse>> GetMessages(Guid rideId, Guid userId);

    Task<MessageResponse> SendMessage(Guid rideId, Guid userId, string text);

    Task<List<UnreadChatResponse>> GetUnreadCounts(Guid userId);

    Task MarkRead(Guid rideId, Guid userId);
}