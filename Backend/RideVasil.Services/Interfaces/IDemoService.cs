using RideVasil.Services.DTOs.Demo;
using RideVasil.Services.DTOs.Users;

namespace RideVasil.Services.Interfaces;

// The demo for visitors who want to try the app without registering (switched on with Demo:Enabled)
public interface IDemoService
{
    Task<DemoInfoResponse> GetInfoAsync();

    // logs in as one of the two shared demo accounts, without a password
    Task<LoginResponse> LoginAsync(string account);

    // rebuilds the demo data once a day (after 04:00 local time); true if it did
    Task<bool> RefreshIfNeededAsync();

    // accepts seat requests that have waited this long on rides of the made-up drivers; returns how many
    Task<int> AcceptWaitingRequestsAsync(TimeSpan waited);
}
