using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Services.DTOs.Passengers
{
    public class ExternalPassengerDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
    }
}
