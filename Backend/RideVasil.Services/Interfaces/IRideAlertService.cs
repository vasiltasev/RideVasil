using RideVasil.Domain.Models;
using RideVasil.Services.DTOs.RideAlerts;

namespace RideVasil.Services.Interfaces
{
    public interface IRideAlertService
    {
        Task<List<RideAlertResponse>> GetMineAsync(Guid userId);

        Task<RideAlertResponse> CreateAsync(Guid userId, CreateRideAlertRequest request);

        Task DeleteAsync(Guid userId, Guid alertId);

        // called when a ride is published; tells everyone whose alert matches. Never throws.
        Task NotifyMatchesAsync(Ride ride);
    }
}
