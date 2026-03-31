using RideVasil.Services.DTOs.Passengers;

namespace RideVasil.Services.DTOs.Rides
{
    public class PastRideResponse
    {
        public Guid RideId { get; set; }

        public string FromCityName { get; set; }

        public string ToCityName { get; set; }

        public DateTime DepartureTime { get; set; }

        public bool IsDriver { get; set; }

        public string DriverName { get; set; }

        public string? DriverProfilePictureUrl { get; set; }

        public List<ExternalPassengerDto> ExternalPassengers { get; set; }


        public Guid DriverId  { get; set; }
    }
}