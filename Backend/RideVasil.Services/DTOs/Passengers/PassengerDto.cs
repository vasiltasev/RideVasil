public class PassengerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public Guid RideRequestId { get; set; }

}