namespace RideVasil.Services.DTOs.Demo;

// what the website needs to know about the demo (empty lists when it's switched off)
public class DemoInfoResponse
{
    public bool Enabled { get; set; }

    public List<DemoAccountResponse> Accounts { get; set; } = new();

    // routes that have demo rides every day
    public List<DemoRouteResponse> Routes { get; set; } = new();
}

public class DemoAccountResponse
{
    // sent back to POST api/demo/login
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}

public class DemoRouteResponse
{
    public int FromCityId { get; set; }

    public string FromCityName { get; set; } = string.Empty;

    public int ToCityId { get; set; }

    public string ToCityName { get; set; } = string.Empty;
}

public class DemoLoginRequest
{
    public string Account { get; set; } = string.Empty;
}
