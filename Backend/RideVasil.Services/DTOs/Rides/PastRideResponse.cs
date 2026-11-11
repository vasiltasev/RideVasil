using RideVasil.Services.DTOs.Passengers;

namespace RideVasil.Services.DTOs.Rides
{
    public class PastRideResponse
    {
        public Guid RideId { get; set; }

        public string FromCityName { get; set; } = string.Empty;

        public string ToCityName { get; set; } = string.Empty;

        public DateTime DepartureTime { get; set; }

        public bool IsDriver { get; set; }

        public string DriverName { get; set; } = string.Empty;

        public string? DriverProfilePictureUrl { get; set; }

        public List<ExternalPassengerDto> ExternalPassengers { get; set; } = new();


        public Guid DriverId  { get; set; }
    }
}