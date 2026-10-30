using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Services.DTOs.Rides
{
    public class UpdateExternalPassengerDto
    {
        public Guid? Id { get; set; }   // null = new passenger
        public string Name { get; set; }
        public string LastName { get; set; }
    }

    public class DriverUpdateRideRequest
    {
        public string CarMake { get; set; }
        public string CarModel { get; set; }
        public int CarYear { get; set; }
        public string LicensePlate { get; set; }
        public string CarColor { get; set; }

        public decimal PricePerSeat { get; set; }
        public string? Notes { get; set; }

        public List<UpdateExternalPassengerDto> ExternalPassengers { get; set; } = new();
    }
}
