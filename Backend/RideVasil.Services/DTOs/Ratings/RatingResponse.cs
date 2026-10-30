namespace RideVasil.Services.DTOs.Ratings;

public class RatingResponse
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }
    public Guid FromUserId { get; set; }
    public string FromUserName { get; set; } = string.Empty;
    public string FromUserLastName { get; set; } = string.Empty;
    public string? FromUserProfilePictureUrl { get; set; }
    public Guid ToUserId { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}
