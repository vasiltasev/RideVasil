namespace RideVasil.Domain.Enums
{
    // Open = waiting for the admin; Resolved = the admin acted on it; Dismissed = no action needed
    public enum ReportStatus
    {
        Open = 0,
        Resolved = 1,
        Dismissed = 2
    }
}
