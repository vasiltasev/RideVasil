namespace RideVasil.Web
{
    // Names of the rate limiting policies registered in Program.cs
    public static class RateLimitPolicies
    {
        public const string Login = "login";

        // confirm email / forgot password / reset password / resend: 10 per minute per IP
        public const string EmailLinks = "email-links";
    }
}
