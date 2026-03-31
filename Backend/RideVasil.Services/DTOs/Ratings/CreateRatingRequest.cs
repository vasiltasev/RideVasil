namespace RideVasil.Services.DTOs.Ratings;

public class CreateRatingRequest
{
    public Guid RideId { get; set; }
    public Guid ToUserId { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }

}
