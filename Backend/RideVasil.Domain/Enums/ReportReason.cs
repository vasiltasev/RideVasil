namespace RideVasil.Domain.Enums
{
    // Why a user was reported (the frontend shows these as a list; numbers must stay stable)
    public enum ReportReason
    {
        UnsafeDriving = 0,
        Harassment = 1,
        NoShow = 2,
        FakeProfile = 3,
        Scam = 4,
        Other = 5
    }
}
