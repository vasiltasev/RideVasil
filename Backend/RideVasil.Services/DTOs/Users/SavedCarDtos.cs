namespace RideVasil.Services.DTOs.Users;

// POST / PUT api/cars
public class SavedCarRequest
{
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Color { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;

    // make this the default car (Create ride starts with it)
    public bool IsDefault { get; set; }
}

public class SavedCarResponse
{
    public Guid Id { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Color { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}
