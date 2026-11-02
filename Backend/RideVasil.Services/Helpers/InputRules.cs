using System.Text.RegularExpressions;
using RideVasil.Services.Exceptions;

namespace RideVasil.Services.Helpers
{
    // The rules for everything users type in. Each method returns the cleaned-up value
    // (trimmed, extra spaces removed, ...) or throws a BadRequestException with a message
    // the frontend shows as is. The frontend checks the same rules (src/utils/validation.js).
    public static partial class InputRules
    {
        public const int NameMin = 2, NameMax = 50;
        public const int EmailMax = 254;
        public const int PasswordMin = 8, PasswordMax = 100;
        public const int PhoneDigitsMin = 8, PhoneDigitsMax = 15;
        public const int MinAge = 14, MaxAge = 100;

        public const int SeatsMin = 1, SeatsMax = 8;
        public const int PriceMin = 1, PriceMax = 5000;
        public const int DepartureMinMinutesAhead = 15, DepartureMaxMonthsAhead = 6;
        public const int CarTextMin = 2, CarTextMax = 30;
        public const int CarColorMax = 20;
        public const int CarYearMin = 1980;
        public const int PlateMin = 4, PlateMax = 12;
        public const int NotesMax = 500;
        public const int ExternalPassengersMax = 7;

        public const int MessageMax = 1000;
        public const int RatingCommentMax = 500;

        // letters (any alphabet), with single spaces, hyphens or apostrophes between them
        [GeneratedRegex(@"^\p{L}+(?:[ '\-]\p{L}+)*$")]
        private static partial Regex NamePattern();

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
        private static partial Regex EmailPattern();

        [GeneratedRegex(@"^\+?[0-9 \-]+$")]
        private static partial Regex PhonePattern();

        [GeneratedRegex(@"^[A-Z0-9]+(?:[ \-][A-Z0-9]+)*$")]
        private static partial Regex PlatePattern();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();

        private static string Clean(string? value) => Spaces().Replace(value?.Trim() ?? "", " ");

        public static string Name(string? value, string field)
        {
            var name = Clean(value);

            if (name.Length == 0)
                throw new BadRequestException($"{field} is required");

            if (name.Length < NameMin || name.Length > NameMax)
                throw new BadRequestException($"{field} must be {NameMin}-{NameMax} characters");

            if (!NamePattern().IsMatch(name))
                throw new BadRequestException($"{field} can only contain letters, spaces, - and '");

            return name;
        }

        public static string Email(string? value)
        {
            var email = (value ?? "").Trim().ToLowerInvariant();

            if (email.Length == 0)
                throw new BadRequestException("Email is required");

            if (email.Length > EmailMax || !EmailPattern().IsMatch(email))
                throw new BadRequestException("Please enter a valid email address");

            return email;
        }

        public static void Password(string? value, string field = "Password")
        {
            var password = value ?? "";

            if (password.Length < PasswordMin || password.Length > PasswordMax ||
                !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                throw new BadRequestException($"{field} must be {PasswordMin}-{PasswordMax} characters and include a letter and a number");
        }

        public static string Phone(string? value)
        {
            var phone = Clean(value);

            if (phone.Length == 0)
                throw new BadRequestException("Phone number is required");

            var digits = phone.Count(char.IsDigit);

            if (!PhonePattern().IsMatch(phone) || digits < PhoneDigitsMin || digits > PhoneDigitsMax)
                throw new BadRequestException($"Please enter a valid phone number ({PhoneDigitsMin}-{PhoneDigitsMax} digits, e.g. 070 123 456)");

            return phone;
        }

        public static DateTime DateOfBirth(DateTime value)
        {
            var birth = DateOnly.FromDateTime(value);
            var today = LocalTime.Today;

            if (birth > today)
                throw new BadRequestException("Date of birth can't be in the future");

            var age = today.Year - birth.Year - (today < birth.AddYears(today.Year - birth.Year) ? 1 : 0);

            if (age < MinAge)
                throw new BadRequestException($"You must be at least {MinAge} years old to register");

            if (age > MaxAge)
                throw new BadRequestException("Please enter a valid date of birth");

            return DateTime.SpecifyKind(birth.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        }

        public static void Seats(int seats)
        {
            if (seats < SeatsMin || seats > SeatsMax)
                throw new BadRequestException($"Seats must be between {SeatsMin} and {SeatsMax}");
        }

        // the driver's "free seats" field: 0 = full
        public static void FreeSeats(int seats)
        {
            if (seats < 0 || seats > SeatsMax)
                throw new BadRequestException($"Free seats must be between 0 and {SeatsMax}");
        }

        public static decimal Price(decimal price)
        {
            if (price < PriceMin || price > PriceMax || price != Math.Floor(price))
                throw new BadRequestException($"Price per seat must be a whole number of denars between {PriceMin} and {PriceMax}");

            return price;
        }

        public static DateTime Departure(DateTime departure)
        {
            var utc = departure.Kind == DateTimeKind.Utc ? departure : DateTime.SpecifyKind(departure, DateTimeKind.Utc);

            if (utc < DateTime.UtcNow.AddMinutes(DepartureMinMinutesAhead))
                throw new BadRequestException($"Departure must be at least {DepartureMinMinutesAhead} minutes from now");

            if (utc > DateTime.UtcNow.AddMonths(DepartureMaxMonthsAhead))
                throw new BadRequestException($"Departure can be at most {DepartureMaxMonthsAhead} months ahead");

            return utc;
        }

        public static string CarText(string? value, string field, int max = CarTextMax)
        {
            var text = Clean(value);

            if (text.Length == 0)
                throw new BadRequestException($"{field} is required");

            if (text.Length < CarTextMin || text.Length > max)
                throw new BadRequestException($"{field} must be {CarTextMin}-{max} characters");

            return text;
        }

        public static int CarYear(int year)
        {
            var max = DateTime.UtcNow.Year + 1;

            if (year < CarYearMin || year > max)
                throw new BadRequestException($"Car year must be between {CarYearMin} and {max}");

            return year;
        }

        public static string LicensePlate(string? value)
        {
            var plate = Clean(value).ToUpperInvariant();

            if (plate.Length == 0)
                throw new BadRequestException("License plate is required");

            if (plate.Length < PlateMin || plate.Length > PlateMax || !PlatePattern().IsMatch(plate))
                throw new BadRequestException($"License plate must be {PlateMin}-{PlateMax} letters and digits (spaces and - allowed), e.g. SK 1234 AB");

            return plate;
        }

        // optional free text: null when empty, otherwise trimmed and at most max characters
        public static string? OptionalText(string? value, int max, string field)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
                return null;

            if (text.Length > max)
                throw new BadRequestException($"{field} can be at most {max} characters");

            return text;
        }

        // required free text (keeps line breaks)
        public static string RequiredText(string? value, int max, string field)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
                throw new BadRequestException($"{field} can't be empty");

            if (text.Length > max)
                throw new BadRequestException($"{field} can be at most {max} characters");

            return text;
        }

        public static void ExternalPassengerCount(int count)
        {
            if (count > ExternalPassengersMax)
                throw new BadRequestException($"You can add at most {ExternalPassengersMax} offline passengers");
        }
    }
}
