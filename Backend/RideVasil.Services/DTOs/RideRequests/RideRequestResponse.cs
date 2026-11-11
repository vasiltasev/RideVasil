using RideVasil.Domain.Enums;
using RideVasil.Services.DTOs.Passengers;

public class RideRequestResponse
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }

    public int FromCityId { get; set; }
    public int ToCityId { get; set; }

    public DateTime DepartureTime { get; set; }

    public RideRequestStatus Status { get; set; }

    public RideStatus RideStatus { get; set; }

    public string PassengerName { get; set; } = string.Empty;
    public string PassengerLastName { get; set; } = string.Empty;

    public string FromCityName { get; set; } = string.Empty;
    public string ToCityName { get; set; } = string.Empty;
    public string DriverName { get; set; } = string.Empty;

    public string DriverLastName { get; set; } = string.Empty;



    public string? DriverProfilePictureUrl { get; set; }
    public string? PassengerProfilePictureUrl { get; set; }

    public Guid DriverId { get; set; }

    public List<PassengerDto> Passengers { get; set; } = new();

    public List<ExternalPassengerDto> ExternalPassengers { get; set; } = new();

    public Guid PassengerId { get; set; }
}
