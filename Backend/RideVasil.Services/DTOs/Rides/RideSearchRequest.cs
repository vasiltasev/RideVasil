using RideVasil.Domain.Enums;

namespace RideVasil.Services.DTOs.Rides;

public class RideSearchRequest
{
    public int FromCityId { get; set; }
    public int ToCityId { get; set; }

    public DateTime? DepartureDate { get; set; }

    public RideStatus? Status { get; set; }
    public int? DriverGender { get; set; } // 0 = Male, 1 = Female, null = both

    public string? SortBy { get; set; }      // "price" or "departure"
    public string? SortOrder { get; set; }   // "asc" or "desc"

    public int? MinSeats { get; set; }          // at least this many seats left
    public decimal? MaxPrice { get; set; }      // price per seat up to this
    public double? MinDriverRating { get; set; } // driver's average rating at least this (1-5)

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
