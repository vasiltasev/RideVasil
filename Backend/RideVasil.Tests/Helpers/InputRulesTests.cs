using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;

namespace RideVasil.Tests.Helpers
{
    // Unit tests for InputRules (RideVasil.Services/Helpers/InputRules.cs):
    // the validation rules for everything users type in.
    //
    // [Fact]   = one test case.
    // [Theory] = the same test run once for every [InlineData] line (each line shows up as its own test).
    public class InputRulesTests
    {
        // Most rules throw BadRequestException with a message the frontend shows as is,
        // so the tests also check the exact message.
        private static void AssertRefused(Action act, string expectedMessage)
        {
            var ex = Assert.Throws<BadRequestException>(act);
            Assert.Equal(expectedMessage, ex.Message);
        }

        // ------------------------------------------------------------------ names

        [Theory]
        [InlineData("Ana", "Ana")]
        [InlineData("  Ana   Marija  ", "Ana Marija")]          // trimmed, extra spaces collapsed
        [InlineData("Ана", "Ана")]                              // Cyrillic letters
        [InlineData("Petrova-Ilieva", "Petrova-Ilieva")]        // hyphen between parts
        [InlineData("O'Neil", "O'Neil")]                        // apostrophe between parts
        public void Name_accepts_letters_and_cleans_up_spaces(string input, string expected)
        {
            Assert.Equal(expected, InputRules.Name(input, "First name"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Name_is_required(string? input)
        {
            AssertRefused(() => InputRules.Name(input, "First name"), "First name is required");
        }

        [Theory]
        [InlineData("A")]                                                        // too short
        [InlineData("Aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]      // 51 letters, too long
        public void Name_must_be_2_to_50_characters(string input)
        {
            AssertRefused(() => InputRules.Name(input, "Last name"), "Last name must be 2-50 characters");
        }

        [Theory]
        [InlineData("Ana2")]
        [InlineData("Ana!")]
        [InlineData("-Ana")]
        public void Name_with_digits_or_symbols_is_refused(string input)
        {
            AssertRefused(() => InputRules.Name(input, "First name"), "First name can only contain letters, spaces, - and '");
        }

        // ------------------------------------------------------------------ email

        [Fact]
        public void Email_is_trimmed_and_lowercased()
        {
            // Arrange: the input, as a user might type it
            var input = "  Ana.Petrova@Example.COM ";

            // Act: call the code we are testing
            var result = InputRules.Email(input);

            // Assert: check the result is what we expect
            Assert.Equal("ana.petrova@example.com", result);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public void Email_is_required(string? input)
        {
            AssertRefused(() => InputRules.Email(input), "Email is required");
        }

        [Theory]
        [InlineData("ana")]
        [InlineData("ana@")]
        [InlineData("ana@example")]
        [InlineData("ana petrova@example.com")]
        [InlineData("ana@@example.com")]
        public void Badly_written_email_is_refused(string input)
        {
            AssertRefused(() => InputRules.Email(input), "Please enter a valid email address");
        }

        // ------------------------------------------------------------------ password

        [Theory]
        [InlineData("Secret12")]          // exactly 8 characters
        [InlineData("my long password 2026")]
        public void Password_with_8_characters_a_letter_and_a_number_is_accepted(string input)
        {
            // no exception = accepted
            InputRules.Password(input);
        }

        [Theory]
        [InlineData("Short1")]            // too short
        [InlineData("onlyletters")]       // no number
        [InlineData("12345678")]          // no letter
        [InlineData("")]
        public void Weak_password_is_refused(string input)
        {
            AssertRefused(() => InputRules.Password(input),
                "Password must be 8-100 characters and include a letter and a number");
        }

        [Fact]
        public void Password_message_uses_the_field_name()
        {
            AssertRefused(() => InputRules.Password("weak", "New password"),
                "New password must be 8-100 characters and include a letter and a number");
        }

        // ------------------------------------------------------------------ phone

        [Theory]
        [InlineData("070 123 456", "070 123 456")]          // kept as typed
        [InlineData("+389 70 123 456", "+389 70 123 456")]
        [InlineData(" 070-123-456 ", "070-123-456")]        // trimmed
        public void Valid_phone_is_kept_as_typed(string input, string expected)
        {
            Assert.Equal(expected, InputRules.Phone(input));
        }

        [Theory]
        [InlineData("1234567")]               // 7 digits, too few
        [InlineData("1234567890123456")]      // 16 digits, too many
        [InlineData("070 abc 456")]           // letters
        public void Invalid_phone_is_refused(string input)
        {
            AssertRefused(() => InputRules.Phone(input),
                "Please enter a valid phone number (8-15 digits, e.g. 070 123 456)");
        }

        [Fact]
        public void Phone_is_required()
        {
            AssertRefused(() => InputRules.Phone("   "), "Phone number is required");
        }

        // ------------------------------------------------------------------ date of birth

        [Fact]
        public void Adult_date_of_birth_is_accepted_as_a_utc_date()
        {
            var twentyYearsAgo = DateTime.UtcNow.AddYears(-20);

            var result = InputRules.DateOfBirth(twentyYearsAgo);

            Assert.Equal(twentyYearsAgo.Date, result);
            Assert.Equal(DateTimeKind.Utc, result.Kind);
        }

        [Fact]
        public void Someone_turning_14_today_can_register()
        {
            var fourteenToday = LocalTime.Today.AddYears(-14).ToDateTime(TimeOnly.MinValue);

            InputRules.DateOfBirth(fourteenToday);
        }

        [Fact]
        public void Under_14_is_refused()
        {
            var thirteenYearsAgo = LocalTime.Today.AddYears(-13).ToDateTime(TimeOnly.MinValue);

            AssertRefused(() => InputRules.DateOfBirth(thirteenYearsAgo), "You must be at least 14 years old to register");
        }

        [Fact]
        public void Date_of_birth_in_the_future_is_refused()
        {
            var tomorrow = LocalTime.Today.AddDays(2).ToDateTime(TimeOnly.MinValue);

            AssertRefused(() => InputRules.DateOfBirth(tomorrow), "Date of birth can't be in the future");
        }

        [Fact]
        public void Date_of_birth_over_100_years_ago_is_refused()
        {
            var longAgo = LocalTime.Today.AddYears(-101).ToDateTime(TimeOnly.MinValue);

            AssertRefused(() => InputRules.DateOfBirth(longAgo), "Please enter a valid date of birth");
        }

        // ------------------------------------------------------------------ seats and price

        [Theory]
        [InlineData(1)]
        [InlineData(8)]
        public void Seats_between_1_and_8_are_accepted(int seats)
        {
            InputRules.Seats(seats);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9)]
        public void Seats_outside_1_to_8_are_refused(int seats)
        {
            AssertRefused(() => InputRules.Seats(seats), "Seats must be between 1 and 8");
        }

        [Fact]
        public void Zero_free_seats_means_full_and_is_allowed()
        {
            InputRules.FreeSeats(0);
        }

        [Fact]
        public void Negative_free_seats_are_refused()
        {
            AssertRefused(() => InputRules.FreeSeats(-1), "Free seats must be between 0 and 8");
        }

        // [InlineData] can't hold decimals (attributes only take simple constants),
        // so the prices are written as double and converted.
        [Theory]
        [InlineData(1)]
        [InlineData(450)]
        [InlineData(5000)]
        public void Whole_price_between_1_and_5000_is_accepted(double price)
        {
            Assert.Equal((decimal)price, InputRules.Price((decimal)price));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5001)]
        [InlineData(10.5)]                // not a whole number
        public void Other_prices_are_refused(double price)
        {
            AssertRefused(() => InputRules.Price((decimal)price),
                "Price per seat must be a whole number of denars between 1 and 5000");
        }

        // ------------------------------------------------------------------ departure

        [Fact]
        public void Departure_in_an_hour_is_accepted_and_marked_as_utc()
        {
            var inOneHour = DateTime.UtcNow.AddHours(1);

            var result = InputRules.Departure(inOneHour);

            Assert.Equal(inOneHour, result);
            Assert.Equal(DateTimeKind.Utc, result.Kind);
        }

        [Fact]
        public void Departure_in_less_than_15_minutes_is_refused()
        {
            AssertRefused(() => InputRules.Departure(DateTime.UtcNow.AddMinutes(5)),
                "Departure must be at least 15 minutes from now");
        }

        [Fact]
        public void Departure_more_than_6_months_ahead_is_refused()
        {
            AssertRefused(() => InputRules.Departure(DateTime.UtcNow.AddMonths(7)),
                "Departure can be at most 6 months ahead");
        }

        // ------------------------------------------------------------------ car

        [Fact]
        public void Car_year_from_1980_to_next_year_is_accepted()
        {
            Assert.Equal(1980, InputRules.CarYear(1980));
            Assert.Equal(DateTime.UtcNow.Year + 1, InputRules.CarYear(DateTime.UtcNow.Year + 1));
        }

        [Fact]
        public void Car_year_outside_the_range_is_refused()
        {
            var max = DateTime.UtcNow.Year + 1;

            AssertRefused(() => InputRules.CarYear(1979), $"Car year must be between 1980 and {max}");
            AssertRefused(() => InputRules.CarYear(max + 1), $"Car year must be between 1980 and {max}");
        }

        [Theory]
        [InlineData("sk 1234 ab", "SK 1234 AB")]       // uppercased
        [InlineData("SK-1234-AB", "SK-1234-AB")]       // hyphens allowed
        [InlineData("  SK  1234  AB ", "SK 1234 AB")]  // spaces cleaned up
        public void License_plate_is_cleaned_and_uppercased(string input, string expected)
        {
            Assert.Equal(expected, InputRules.LicensePlate(input));
        }

        [Theory]
        [InlineData("SK1")]                // too short
        [InlineData("SK_1234_AB")]         // underscore
        [InlineData("SK 1234 AB 12345")]   // too long
        public void Invalid_license_plate_is_refused(string input)
        {
            AssertRefused(() => InputRules.LicensePlate(input),
                "License plate must be 4-12 letters and digits (spaces and - allowed), e.g. SK 1234 AB");
        }

        [Fact]
        public void License_plate_is_required()
        {
            AssertRefused(() => InputRules.LicensePlate("  "), "License plate is required");
        }

        [Fact]
        public void Car_text_is_required()
        {
            AssertRefused(() => InputRules.CarText("  ", "Car make"), "Car make is required");
        }

        [Fact]
        public void Car_text_is_trimmed()
        {
            Assert.Equal("Volkswagen Golf", InputRules.CarText("  Volkswagen   Golf ", "Car model"));
        }

        [Theory]
        [InlineData("V")]                                   // too short
        [InlineData("Vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv")]     // 31 characters, too long
        public void Car_text_must_be_2_to_30_characters(string input)
        {
            AssertRefused(() => InputRules.CarText(input, "Car make"), "Car make must be 2-30 characters");
        }

        [Fact]
        public void At_most_7_offline_passengers()
        {
            InputRules.ExternalPassengerCount(7);
            AssertRefused(() => InputRules.ExternalPassengerCount(8), "You can add at most 7 offline passengers");
        }

        // ------------------------------------------------------------------ free text

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public void Empty_optional_text_becomes_null(string? input)
        {
            Assert.Null(InputRules.OptionalText(input, 500, "Notes"));
        }

        [Fact]
        public void Optional_text_is_trimmed_and_has_a_maximum()
        {
            Assert.Equal("Meet at the mall", InputRules.OptionalText("  Meet at the mall  ", 500, "Notes"));
            AssertRefused(() => InputRules.OptionalText(new string('x', 501), 500, "Notes"), "Notes can be at most 500 characters");
        }

        [Fact]
        public void Required_text_cant_be_empty()
        {
            AssertRefused(() => InputRules.RequiredText("   ", 1000, "Message"), "Message can't be empty");
        }

        [Fact]
        public void Required_text_is_trimmed_and_has_a_maximum()
        {
            Assert.Equal("See you at 8", InputRules.RequiredText("  See you at 8  ", 1000, "Message"));
            AssertRefused(() => InputRules.RequiredText(new string('x', 1001), 1000, "Message"), "Message can be at most 1000 characters");
        }
    }
}
