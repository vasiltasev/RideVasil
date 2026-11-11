using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Services.DTOs.Rides
{
    public class UpdateExternalPassengerDto
    {
        public Guid? Id { get; set; }   // null = new passenger
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
    }

    public class DriverUpdateRideRequest
    {
        public string CarMake { get; set; } = string.Empty;
        public string CarModel { get; set; } = string.Empty;
        public int CarYear { get; set; }
        public string LicensePlate { get; set; } = string.Empty;
        public string CarColor { get; set; } = string.Empty;

        public decimal PricePerSeat { get; set; }
        public string? Notes { get; set; }

        public List<UpdateExternalPassengerDto> ExternalPassengers { get; set; } = new();
    }
}
