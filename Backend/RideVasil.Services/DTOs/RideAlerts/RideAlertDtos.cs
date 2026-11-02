namespace RideVasil.Services.DTOs.RideAlerts;

// POST api/ride-alerts
public class CreateRideAlertRequest
{
    public int FromCityId { get; set; }

    public int ToCityId { get; set; }

    // a local calendar day ("2026-11-14"); null = any date
    public DateOnly? Date { get; set; }
}

public class RideAlertResponse
{
    public Guid Id { get; set; }

    public int FromCityId { get; set; }
    public string FromCityName { get; set; } = string.Empty;

    public int ToCityId { get; set; }
    public string ToCityName { get; set; } = string.Empty;

    public DateOnly? Date { get; set; }

    public DateTime CreatedAt { get; set; }
}
