namespace RideVasil.Services.DTOs.Messages;

public class MessageResponse
{
    public Guid Id { get; set; }

    public Guid RideId { get; set; }

    public Guid SenderId { get; set; }

    public string SenderName { get; set; }

    public string SenderProfilePictureUrl { get; set; }

    public string Text { get; set; }

    public DateTime CreatedAt { get; set; }
}