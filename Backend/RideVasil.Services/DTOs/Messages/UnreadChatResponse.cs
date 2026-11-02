namespace RideVasil.Services.DTOs.Messages;

// Unread messages in one ride's group chat (only rides with at least one unread message are returned)
public class UnreadChatResponse
{
    public Guid RideId { get; set; }

    // true = the user drives this ride (chat lives on "My rides"), false = passenger ("Upcoming rides")
    public bool AsDriver { get; set; }

    public int Count { get; set; }
}
