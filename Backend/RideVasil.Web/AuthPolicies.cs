namespace RideVasil.Web
{
    // Authorization policy names registered in Program.cs.
    // A plain [Authorize] means "a regular user" (the default policy); the admin account can't use it.
    public static class AuthPolicies
    {
        // any signed-in account, user or admin (e.g. /users/me, change password)
        public const string AnyAccount = "AnyAccount";
    }
}
