using RideVasil.Services.Localization;

namespace RideVasil.Web
{
    public static class HttpContextLanguage
    {
        // the language chosen on the website (frontend: src/api/axios.js)
        public static string Language(this HttpContext context) => context.Request.Headers.AcceptLanguage.ToString();

        // an English message in the language of this request
        public static string Translate(this HttpContext context, string message) => Translator.Message(message, context.Language());
    }
}
