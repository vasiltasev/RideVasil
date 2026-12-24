using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Demo;
using RideVasil.Services.DTOs.Demo;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations;

public class DemoService : IDemoService
{
    // the hour (local time) after which the data of the previous day is rebuilt
    private const int RefreshHour = 4;

    private readonly IDemoRepository _demoRepository;
    private readonly ICityRepository _cityRepository;
    private readonly IUserService _userService;
    private readonly IRideRequestService _rideRequestService;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _time;

    private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    private bool Enabled => IsEnabled(_configuration);

    public DemoService(
        IDemoRepository demoRepository,
        ICityRepository cityRepository,
        IUserService userService,
        IRideRequestService rideRequestService,
        IConfiguration configuration,
        TimeProvider time)
    {
        _demoRepository = demoRepository;
        _cityRepository = cityRepository;
        _userService = userService;
        _rideRequestService = rideRequestService;
        _configuration = configuration;
        _time = time;
    }

    public static bool IsEnabled(IConfiguration configuration) =>
        bool.TryParse(configuration["Demo:Enabled"], out var enabled) && enabled;

    public async Task<DemoInfoResponse> GetInfoAsync()
    {
        if (!Enabled)
            return new DemoInfoResponse();

        var cityIds = (await _cityRepository.GetAllAsync()).ToDictionary(c => c.Name, c => c.Id);

        return new DemoInfoResponse
        {
            Enabled = true,
            Accounts = new[] { DemoPeople.Ana, DemoPeople.Marko }
                .Select(p => new DemoAccountResponse { Key = p.Name.ToLowerInvariant(), Name = p.Name })
                .ToList(),
            Routes = DemoRoutes.All
                .Select(r => new DemoRouteResponse
                {
                    FromCityId = cityIds[r.From],
                    FromCityName = r.From,
                    ToCityId = cityIds[r.To],
                    ToCityName = r.To
                })
                .ToList()
        };
    }

    public async Task<LoginResponse> LoginAsync(string account)
    {
        if (!Enabled)
            throw new NotFoundException("The demo is not available");

        var person = new[] { DemoPeople.Ana, DemoPeople.Marko }
            .FirstOrDefault(p => p.Name.Equals(account?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new BadRequestException("Unknown demo account");

        return await _userService.LoginToDemoAsync(person.Id)
            ?? throw new NotFoundException("The demo is not available right now");
    }

    public async Task<bool> RefreshIfNeededAsync()
    {
        if (!Enabled)
            return false;

        var freshSince = StartOfDemoDay();

        if (await _demoRepository.GetLastRefreshAsync(DemoPeople.HostIds) >= freshSince)
            return false;

        // nobody knows this password: visitors log in with the demo buttons only, so they can't
        // change the password or delete the account (both ask for the current password)
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

        var data = DemoDataBuilder.Build(UtcNow, await _cityRepository.GetAllAsync(), passwordHash);

        return await _demoRepository.ReplaceAsync(data, DemoPeople.HostIds, freshSince);
    }

    public async Task<int> AcceptWaitingRequestsAsync(TimeSpan waited)
    {
        if (!Enabled)
            return 0;

        var accepted = 0;

        foreach (var request in await _demoRepository.GetWaitingRequestsAsync(DemoPeople.HostIds, UtcNow - waited))
        {
            try
            {
                // the normal way a driver accepts: takes the seat and notifies the passenger live
                await _rideRequestService.AcceptAsync(request.RequestId, request.DriverId);
                accepted++;
            }
            catch (Exception ex) when (ex is BadRequestException or NotFoundException)
            {
                // cancelled in the meantime, or somebody else got the last seat
            }
        }

        return accepted;
    }

    // the last time the clock showed 04:00 in North Macedonia
    private DateTime StartOfDemoDay()
    {
        var local = LocalTime.FromUtc(UtcNow);
        var day = local.Hour < RefreshHour ? local.Date.AddDays(-1) : local.Date;
        return TimeZoneInfo.ConvertTimeToUtc(day.AddHours(RefreshHour), LocalTime.Zone);
    }
}
