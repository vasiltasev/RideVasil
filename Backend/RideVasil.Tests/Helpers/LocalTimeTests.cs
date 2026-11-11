using RideVasil.Services.Helpers;

namespace RideVasil.Tests.Helpers
{
    // Unit tests for LocalTime: rides are stored in UTC, users see North Macedonian time.
    // North Macedonia is UTC+1 in winter and UTC+2 in summer; the clocks change at 01:00 UTC
    // on the last Sunday of March (forward) and of October (back). In 2026: 29 March and 25 October.
    public class LocalTimeTests
    {
        private static DateTime Utc(int month, int day, int hour, int minute = 0) =>
            new(2026, month, day, hour, minute, 0, DateTimeKind.Utc);

        [Theory]
        [InlineData(11, 11, 12, 13)]   // winter: +1
        [InlineData(1, 15, 8, 9)]
        [InlineData(7, 1, 12, 14)]     // summer: +2
        [InlineData(8, 20, 6, 8)]
        public void Times_are_shown_in_North_Macedonian_time(int month, int day, int utcHour, int expectedLocalHour)
        {
            Assert.Equal(expectedLocalHour, LocalTime.FromUtc(Utc(month, day, utcHour)).Hour);
        }

        [Fact]
        public void In_March_the_clocks_jump_from_2_to_3()
        {
            Assert.Equal(new DateTime(2026, 3, 29, 1, 59, 0), LocalTime.FromUtc(Utc(3, 29, 0, 59)));
            Assert.Equal(new DateTime(2026, 3, 29, 3, 0, 0), LocalTime.FromUtc(Utc(3, 29, 1, 0)));
        }

        [Fact]
        public void In_October_the_clocks_go_back_from_3_to_2()
        {
            Assert.Equal(new DateTime(2026, 10, 25, 2, 59, 0), LocalTime.FromUtc(Utc(10, 25, 0, 59)));
            Assert.Equal(new DateTime(2026, 10, 25, 2, 0, 0), LocalTime.FromUtc(Utc(10, 25, 1, 0)));
        }

        [Fact]
        public void Late_evening_UTC_is_already_the_next_day_locally()
        {
            // this is why "today" and the date of a ride are worked out in local time
            Assert.Equal(new DateOnly(2026, 11, 12), DateOnly.FromDateTime(LocalTime.FromUtc(Utc(11, 11, 23, 30))));
        }

        [Fact]
        public void A_time_without_a_kind_is_treated_as_UTC()
        {
            // values read from the database can come back as "Unspecified"
            var unspecified = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Unspecified);

            Assert.Equal(13, LocalTime.FromUtc(unspecified).Hour);
        }

        [Fact]
        public void A_local_day_starts_at_23_00_UTC_in_winter_and_22_00_UTC_in_summer()
        {
            Assert.Equal(new DateTime(2026, 11, 13, 23, 0, 0, DateTimeKind.Utc), LocalTime.StartOfDayUtc(new DateOnly(2026, 11, 14)));
            Assert.Equal(new DateTime(2026, 7, 13, 22, 0, 0, DateTimeKind.Utc), LocalTime.StartOfDayUtc(new DateOnly(2026, 7, 14)));
            Assert.Equal(DateTimeKind.Utc, LocalTime.StartOfDayUtc(new DateOnly(2026, 7, 14)).Kind);
        }

        [Fact]
        public void The_day_the_clocks_jump_forward_is_23_hours_long()
        {
            var length = LocalTime.StartOfDayUtc(new DateOnly(2026, 3, 30)) - LocalTime.StartOfDayUtc(new DateOnly(2026, 3, 29));

            Assert.Equal(TimeSpan.FromHours(23), length);
        }

        [Fact]
        public void The_time_zone_is_found_on_this_machine()
        {
            // Linux/Docker calls it "Europe/Skopje", Windows "Central European Standard Time";
            // if neither existed the app would silently fall back to UTC
            Assert.NotEqual(TimeZoneInfo.Utc, LocalTime.Zone);
        }
    }
}
