namespace RideVasil.Services.Helpers
{
    // Departure times are stored in UTC; dates and times shown to users are North Macedonian time.
    public static class LocalTime
    {
        public static readonly TimeZoneInfo Zone = FindZone();

        private static TimeZoneInfo FindZone()
        {
            foreach (var id in new[] { "Europe/Skopje", "Central European Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (Exception) { /* try the next name */ }
            }

            return TimeZoneInfo.Utc;
        }

        public static DateTime FromUtc(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

        public static DateOnly Today => DateOnly.FromDateTime(FromUtc(DateTime.UtcNow));
    }
}
