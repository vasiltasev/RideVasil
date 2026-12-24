using System.Text.RegularExpressions;
using NSubstitute;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services;
using RideVasil.Services.Demo;
using RideVasil.Services.Helpers;
using RideVasil.Services.Implementations;
using RideVasil.Services.Localization;

namespace RideVasil.Tests.Localization
{
    public class TranslatorTests
    {
        [Theory]
        [InlineData("mk", true)]
        [InlineData("mk-MK,mk;q=0.9,en;q=0.8", true)]
        [InlineData("en", false)]
        [InlineData("en-US,mk;q=0.5", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void The_first_language_of_the_header_decides(string? header, bool macedonian) =>
            Assert.Equal(macedonian, Translator.IsMacedonian(header));

        [Theory]
        [InlineData("Ride not found", "Возењето не е пронајдено")]
        [InlineData("First name is required", "Полето „Име“ е задолжително")]
        [InlineData("Email is required", "Внесете е-пошта")]   // its own text wins over "{0} is required"
        [InlineData("Car color must be 2-20 characters", "Полето „Боја“ мора да има 2-20 знаци")]
        [InlineData("New password must be 8-100 characters and include a letter and a number",
            "Полето „Нова лозинка“ мора да има 8-100 знаци, со барем една буква и една цифра")]
        [InlineData("This account is suspended until 14 Nov 2026, 13:00. Please contact Ride Fixer support if you have questions.",
            "Оваа сметка е суспендирана до 14 ное 2026, 13:00. Ако имате прашања, контактирајте ја поддршката на Ride Fixer.")]
        public void Messages_are_translated_with_their_values(string english, string macedonian)
        {
            Assert.Equal(macedonian, Translator.Message(english, "mk"));
            Assert.Equal(english, Translator.Message(english, "en"));
        }

        [Theory]
        [InlineData("Ana Petrovska requested a seat on Skopje → Kriva Palanka", "Ana Petrovska бара место за возењето Скопје → Крива Паланка")]
        [InlineData("Marko left your ride Skopje → Ohrid", "Marko се откажа од вашето возење Скопје → Охрид")]
        [InlineData("A passenger left your ride Skopje → Ohrid (their account was closed)",
            "Патник се откажа од вашето возење Скопје → Охрид (сметката е затворена)")]
        [InlineData("Your ride Skopje → Ohrid was marked complete automatically.", "Возењето Скопје → Охрид е автоматски означено како завршено.")]
        [InlineData("New ride Skopje → Štip on Sat 26 Dec at 07:30 · 450 MKD", "Ново возење Скопје → Штип на саб 26 дек во 07:30 · 450 ден.")]
        [InlineData("A seat opened up on Skopje → Ohrid (Sun 5 Sept at 09:00). Request it now, first come, first served.",
            "Се ослободи место за Скопје → Охрид (нед 5 сеп во 09:00). Побарајте го веднаш, го добива првиот што ќе го побара.")]
        [InlineData("The ride Skopje → Ohrid was cancelled by Ride Fixer support. Reason: Bad weather. Sorry!",
            "Поддршката на Ride Fixer го откажа возењето Скопје → Охрид. Причина: Bad weather. Sorry!")]
        [InlineData("The ride Skopje → Ohrid you were waiting for was cancelled", "Возењето Скопје → Охрид на кое чекавте е откажано")]
        [InlineData("The ride Skopje → Ohrid you were waiting for was removed", "Возењето Скопје → Охрид на кое чекавте е отстрането")]
        public void Notifications_are_translated_with_names_routes_and_dates(string english, string macedonian) =>
            Assert.Equal(macedonian, Translator.Notification("Any", english, "mk"));

        [Theory]
        [InlineData(NotificationTypes.Announcement)]
        [InlineData(NotificationTypes.AdminMessage)]
        public void What_an_admin_wrote_is_never_changed(string type)
        {
            const string text = "Marko left your ride Skopje → Ohrid";

            Assert.Equal(text, Translator.Notification(type, text, "mk"));
        }

        [Fact]
        public void An_unknown_text_stays_in_english() =>
            Assert.Equal("Something brand new", Translator.Message("Something brand new", "mk"));
    }

    // Reads the services' source code: a new message without a Macedonian version fails here.
    public class TranslationCoverageTests
    {
        private static readonly string ServicesFolder = FindServicesFolder();

        private static string FindServicesFolder()
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "RideVasil.slnx")))
                folder = folder.Parent;

            return Path.Combine(folder?.FullName ?? throw new InvalidOperationException("RideVasil.slnx not found"), "RideVasil.Services");
        }

        // the admin panel is English only
        private static IEnumerable<string> SourceFiles() =>
            Directory.EnumerateFiles(ServicesFolder, "*.cs", SearchOption.AllDirectories)
                .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]") && Path.GetFileName(f) != "AdminService.cs");

        // "{ride.Name} is late" -> "7 is late"
        private static string FillIn(string literal, string value) =>
            Regex.Replace(literal, @"\{[^{}]+\}", value).Replace("\\\"", "\"");

        [Fact]
        public void Every_error_has_a_macedonian_version()
        {
            var literals = SourceFiles()
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"new (?:BadRequest|NotFound|Forbidden)Exception\((?<args>.*?)\);", RegexOptions.Singleline))
                // the date format inside the "suspended until" message is not a text; that message has its own test
                .Select(m => Regex.Replace(m.Groups["args"].Value, @"\{LocalTime[^}]*\}", "{date}"))
                .SelectMany(args => Regex.Matches(args, @"""(?<text>(?:[^""\\]|\\.)+)""").Select(m => m.Groups["text"].Value))
                .Distinct()
                .ToList();

            Assert.True(literals.Count > 80, $"only {literals.Count} messages found: does the pattern still fit the code?");
            Assert.DoesNotContain(literals, l => Translator.Message(FillIn(l, "7"), "mk") == FillIn(l, "7"));
            Assert.NotEqual(EmailConfirmation.Required, Translator.Message(EmailConfirmation.Required, "mk"));
        }

        [Fact]
        public void Every_notification_about_a_ride_has_a_macedonian_version()
        {
            var literals = SourceFiles()
                .Where(f => !f.Contains("Demo"))
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\$""(?<text>[^""\n]*(?:Route\(ride\)|\{route\})[^""\n]*)"""))
                // {when} is "Sat 26 Dec at 09:00"
                .Select(m => FillIn(m.Groups["text"].Value.Replace("{when}", "Sat 26 Dec at 09:00"), "7"))
                // sentences with quotes inside { } are cut off here; TranslatorTests checks those directly
                .Where(text => !text.Contains('{'))
                .Distinct()
                .ToList();

            Assert.True(literals.Count >= 12, $"only {literals.Count} notifications found: does the pattern still fit the code?");
            Assert.DoesNotContain(literals, l => Translator.Notification("Any", l, "mk") == l);
        }

        [Fact]
        public void The_demo_notifications_are_translated()
        {
            var cities = MacedonianTexts.Cities.Keys.Select((name, i) => new City { Id = i + 1, Name = name });
            var notifications = DemoDataBuilder.Build(DateTime.UtcNow, cities, "hash").Notifications;

            Assert.All(notifications, n => Assert.NotEqual(n.Message, Translator.Notification(n.Type, n.Message, "mk")));
        }

        [Fact]
        public void Both_languages_fill_in_the_same_values()
        {
            static string Placeholders(string text) => string.Concat(Regex.Matches(text, @"\{\d\}").Select(m => m.Value).Distinct().Order());

            Assert.All(MacedonianTexts.Messages.Concat(MacedonianTexts.Notifications),
                t => Assert.Equal(Placeholders(t.Key), Placeholders(t.Value)));
        }
    }

    public class CitySearchTests
    {
        private readonly ICityRepository _cities = Substitute.For<ICityRepository>();

        [Fact]
        public async Task Cities_are_found_by_their_macedonian_name()
        {
            _cities.GetAllAsync().Returns(new[] { "Skopje", "Ohrid", "Štip", "Krusevo" }.Select((n, i) => new City { Id = i + 1, Name = n }).ToList());
            var service = new CityService(_cities);

            Assert.Equal(new[] { "Skopje" }, (await service.SearchCitiesAsync("ско")).Select(c => c.Name));
            Assert.Equal(new[] { "Štip" }, (await service.SearchCitiesAsync("Штип")).Select(c => c.Name));
            Assert.Empty(await service.SearchCitiesAsync("Париз"));
            await _cities.DidNotReceiveWithAnyArgs().SearchCitiesAsync(default!);
        }

        [Fact]
        public async Task Latin_letters_still_search_the_database()
        {
            _cities.SearchCitiesAsync("Oh").Returns(new List<City> { new() { Id = 2, Name = "Ohrid" } });

            Assert.Equal("Ohrid", Assert.Single(await new CityService(_cities).SearchCitiesAsync("Oh")).Name);
        }
    }
}
