using RideVasil.Services.DTOs.Passengers;

namespace RideVasil.Services.DTOs.Rides;

public class CreateRideRequest
{
    public int FromCityId { get; set; }
    public int ToCityId { get; set; }

    public DateTime DepartureTime { get; set; }

    public int AvailableSeats { get; set; }
    public decimal PricePerSeat { get; set; }
    
    public string? Notes { get; set; }

    public string CarMake { get; set; } = string.Empty;

    public string CarModel { get; set; } = string.Empty;

    public int CarYear { get; set; }

    public string LicensePlate { get; set; } = string.Empty;

    public string CarColor { get; set; } = string.Empty;

    public List<ExternalPassengerCreateDto>? ExternalPassengers { get; set; }
}
