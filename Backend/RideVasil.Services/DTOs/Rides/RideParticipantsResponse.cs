using RideVasil.Services.DTOs.Passengers;

namespace RideVasil.Services.DTOs.Rides
{
    public class RideParticipantsResponse
    {
        public bool IsDriver { get; set; }

        public ParticipantDto Driver { get; set; }

        public List<ExternalPassengerDto> ExternalPassengers { get; set; }

        public List<ParticipantDto> Passengers { get; set; }
    }

    public class ParticipantDto
    {
        public Guid Id { get; set; }

        public string Name { get; set; }

        public string LastName { get; set; }


        public string? ProfilePictureUrl { get; set; }
    }
}