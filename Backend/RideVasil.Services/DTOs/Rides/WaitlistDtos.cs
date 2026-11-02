namespace RideVasil.Services.DTOs.Rides;

// POST api/rides/{rideId}/waitlist
public class WaitlistJoinResponse
{
    // 1 = first in line
    public int Position { get; set; }
}

// GET api/waitlists: a ride the user is waiting for
public class WaitlistItemResponse
{
    public Guid RideId { get; set; }

    public int FromCityId { get; set; }
    public string FromCityName { get; set; } = string.Empty;

    public int ToCityId { get; set; }
    public string ToCityName { get; set; } = string.Empty;

    public DateTime DepartureTime { get; set; }

    public Guid DriverId { get; set; }
    public string DriverName { get; set; } = string.Empty;
    public string DriverLastName { get; set; } = string.Empty;
    public string? DriverProfilePictureUrl { get; set; }

    public decimal PricePerSeat { get; set; }

    // above 0 means a seat is free right now and can be requested
    public int AvailableSeats { get; set; }

    public int Position { get; set; }
    public int WaitingCount { get; set; }

    public DateTime JoinedAt { get; set; }
}
