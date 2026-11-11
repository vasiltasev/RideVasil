namespace RideVasil.Domain.Enums
{
    // what a one-time email link is for (stored as a number, so don't reorder)
    public enum EmailTokenPurpose
    {
        ConfirmEmail = 0,
        ResetPassword = 1
    }
}
