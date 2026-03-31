using RideVasil.Domain.Enums;
using RideVasil.Services.DTOs.Passengers;

namespace RideVasil.Services.DTOs.Rides;

public class RideResponse
{
    public Guid Id { get; set; }
    public Guid DriverId { get; set; }

    public string DriverName { get; set; }

    public string DriverLastName { get; set; }
    public int FromCityId { get; set; }
    public int ToCityId { get; set; }

    public string FromCityName { get; set; }

    public string ToCityName { get; set; }

    public DateTime DepartureTime { get; set; }

    public RideStatus Status { get; set; }

    public double DriverRating { get; set; }
    public int AvailableSeats { get; set; }
    public decimal PricePerSeat { get; set; }
    public string? Notes { get; set; }

    public string? DriverProfilePictureUrl { get; set; }

    public RideRequestStatus? MyRequestStatus { get; set; }

    public List<PassengerDto> Passengers { get; set; }

    public string CarMake { get; set; }

    public string CarModel { get; set; }

    public int CarYear { get; set; }

    public string LicensePlate { get; set; }

    public string CarColor { get; set; }

    public List<ExternalPassengerDto> ExternalPassengers { get; set; }

}
