using System.Text.RegularExpressions;
using RideVasil.Services.Implementations;

namespace RideVasil.Services.Localization
{
    // Translates finished English texts ("Ana Petrovska requested a seat on Skopje → Ohrid") with the
    // tables in MacedonianTexts: it finds the entry the text was made from, reads the filled-in parts
    // back out, and puts them into the Macedonian sentence. Services keep writing plain English and
    // don't need to know the reader's language. Unknown texts come back unchanged.
    public static class Translator
    {
        public const string Macedonian = "mk";

        private sealed record Template(Regex Pattern, string Translation, int FixedLength);

        private static readonly List<Template> MessageTemplates = Compile(MacedonianTexts.Messages);
        private static readonly List<Template> NotificationTemplates = Compile(MacedonianTexts.Notifications);

        // "Sat 26 Dec" or "14 Nov 2026, 13:00"
        private static readonly Regex Date = new(@"^([A-Z][a-z]{2} )?\d{1,2} [A-Z][a-z]{2,3}( \d{4}, \d{2}:\d{2})?$");
        private static readonly Regex Word = new("[A-Za-z]+");

        // the Accept-Language header the website sends with every request: "mk" or "en"
        public static bool IsMacedonian(string? language) =>
            language != null && Regex.IsMatch(language, @"^\s*mk\b", RegexOptions.IgnoreCase);

        public static string Message(string text, string? language) =>
            IsMacedonian(language) ? Translate(text, MacedonianTexts.Messages, MessageTemplates) : text;

        public static string Notification(string type, string text, string? language)
        {
            // written by an admin: free text, not one of our sentences
            if (!IsMacedonian(language) || type is NotificationTypes.Announcement or NotificationTypes.AdminMessage)
                return text;

            return Translate(text, MacedonianTexts.Notifications, NotificationTemplates);
        }

        private static string Translate(string text, IReadOnlyDictionary<string, string> exact, List<Template> templates)
        {
            if (exact.TryGetValue(text, out var translation))
                return translation;

            foreach (var template in templates)
            {
                var match = template.Pattern.Match(text);
                if (!match.Success)
                    continue;

                return Regex.Replace(template.Translation, @"\{(\d)\}", m => Part(match.Groups["p" + m.Groups[1].Value].Value));
            }

            return text;
        }

        // a filled-in part: a route, a city, a field name, a date, or something that stays as it is (a person's name)
        private static string Part(string value)
        {
            var route = value.Split(" → ");
            if (route.Length == 2)
                return $"{City(route[0])} → {City(route[1])}";

            if (MacedonianTexts.Fields.TryGetValue(value, out var field))
                return field;

            if (Date.IsMatch(value))
                return Word.Replace(value, m => MacedonianTexts.DateWords.GetValueOrDefault(m.Value, m.Value));

            return value;
        }

        private static string City(string name) => MacedonianTexts.Cities.GetValueOrDefault(name, name);

        // Only the entries with {0}. The most specific one (with the most fixed text) is tried first, because
        // "{0} left your ride {1}" would also match "A passenger left your ride ... (their account was closed)".
        private static List<Template> Compile(IReadOnlyDictionary<string, string> texts) =>
            texts.Where(t => t.Key.Contains("{0}"))
                .Select(t => new Template(
                    new Regex("^" + Regex.Replace(Regex.Escape(t.Key), @"\\\{(\d)}", "(?<p$1>.+?)") + "$", RegexOptions.Singleline),
                    t.Value,
                    Regex.Replace(t.Key, @"\{\d\}", "").Length))
                .OrderByDescending(t => t.FixedLength)
                .ToList();
    }
}
