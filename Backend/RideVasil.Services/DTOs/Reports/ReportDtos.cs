using RideVasil.Domain.Enums;

namespace RideVasil.Services.DTOs.Reports;

// POST api/reports (a user reports another user)
public class CreateReportRequest
{
    public Guid ReportedUserId { get; set; }

    public ReportReason Reason { get; set; }

    public string? Comment { get; set; }
}

// POST api/admin/reports/{id}/close
public class CloseReportRequest
{
    // Resolved or Dismissed
    public ReportStatus Status { get; set; }

    // the admin's private note
    public string? Note { get; set; }
}

public class AdminReportItem
{
    public Guid Id { get; set; }

    public Guid ReporterId { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public string ReporterEmail { get; set; } = string.Empty;

    public Guid ReportedUserId { get; set; }
    public string ReportedUserName { get; set; } = string.Empty;
    public string ReportedUserEmail { get; set; } = string.Empty;
    public bool ReportedUserIsSuspended { get; set; }
    public bool ReportedUserIsDeleted { get; set; }

    public ReportReason Reason { get; set; }
    public string? Comment { get; set; }
    public ReportStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedByName { get; set; }
    public string? AdminNote { get; set; }

    public int SharedRides { get; set; }
    public int ReportsAboutUser { get; set; }
}

public class OpenReportCountResponse
{
    public int Count { get; set; }
}
