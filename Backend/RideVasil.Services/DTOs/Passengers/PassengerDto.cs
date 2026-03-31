public class PassengerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; }

    public string LastName { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public Guid RideRequestId { get; set; }

}