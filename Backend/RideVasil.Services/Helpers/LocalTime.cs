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

        // the UTC moment a local calendar day starts, e.g. 15 Nov 00:00 in Skopje = 14 Nov 23:00 UTC
        public static DateTime StartOfDayUtc(DateOnly day) =>
            TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), Zone);
    }
}
