using System.Net;

namespace RideVasil.Services.Email
{
    // The emails the app sends, in the Ride Fixer colours. Each has an HTML version and a plain-text
    // version (some email apps show only text, and spam filters like having both).
    // Email clients ignore <style> blocks and CSS variables, so everything is inline with real colours.
    public static class EmailTemplates
    {
        public record EmailContent(string Subject, string Html, string Text);

        public static EmailContent ConfirmEmail(string firstName, string link) => Build(
            subject: "Confirm your email for Ride Fixer",
            firstName: firstName,
            intro: "Thanks for joining Ride Fixer! Please confirm your email address so you can create rides and request seats.",
            button: "Confirm my email",
            link: link,
            note: "This link works once and expires in 24 hours. If you didn't create an account, you can ignore this email.");

        public static EmailContent ResetPassword(string firstName, string link) => Build(
            subject: "Reset your Ride Fixer password",
            firstName: firstName,
            intro: "We received a request to reset your password. Click the button below to choose a new one.",
            button: "Choose a new password",
            link: link,
            note: "This link works once and expires in 1 hour. If you didn't ask for this, you can ignore this email: your password stays the same.");

        // a message an admin sent to one user (also shown under the bell)
        public static EmailContent AdminMessage(string firstName, string message, string link) => Build(
            subject: "A message from Ride Fixer",
            firstName: firstName,
            intro: message,
            button: "Open Ride Fixer",
            link: link,
            note: "This message was sent to you by the Ride Fixer team. You can also find it under the bell in the app.");

        private static EmailContent Build(string subject, string firstName, string intro, string button, string link, string note)
        {
            var name = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(firstName) ? "there" : firstName);
            var href = WebUtility.HtmlEncode(link);

            var html = $@"<!doctype html>
<html><body style=""margin:0;padding:0;background:#F5F5DC;font-family:Lato,Arial,sans-serif;color:#32251F;"">
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background:#F5F5DC;padding:32px 16px;"">
    <tr><td align=""center"">
      <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""max-width:520px;background:#FFFEF8;border:1px solid #E3DFCA;border-radius:18px;"">
        <tr><td style=""padding:28px 28px 8px;"">
          <span style=""display:inline-block;background:#E35336;color:#FFFFFF;border-radius:10px;padding:6px 10px;font-weight:900;"">ride fixer</span>
        </td></tr>
        <tr><td style=""padding:12px 28px 0;font-size:20px;font-weight:700;"">Hi {name},</td></tr>
        <tr><td style=""padding:10px 28px 0;font-size:15px;line-height:1.5;color:#32251F;"">{WebUtility.HtmlEncode(intro)}</td></tr>
        <tr><td style=""padding:24px 28px;"">
          <a href=""{href}"" style=""display:inline-block;background:#E35336;color:#FFFFFF;text-decoration:none;font-weight:700;font-size:14px;padding:13px 22px;border-radius:10px;"">{WebUtility.HtmlEncode(button)}</a>
        </td></tr>
        <tr><td style=""padding:0 28px;font-size:13px;line-height:1.5;color:#796A5D;"">
          If the button doesn't work, copy this link into your browser:<br>
          <a href=""{href}"" style=""color:#A0522D;word-break:break-all;"">{href}</a>
        </td></tr>
        <tr><td style=""padding:16px 28px 28px;font-size:13px;line-height:1.5;color:#796A5D;"">{WebUtility.HtmlEncode(note)}</td></tr>
      </table>
      <p style=""font-size:12px;color:#796A5D;margin:16px 0 0;"">Ride Fixer · A better way to go together.</p>
    </td></tr>
  </table>
</body></html>";

            var text = $"Hi {firstName},\n\n{intro}\n\n{button}: {link}\n\n{note}\n\nRide Fixer · A better way to go together.";

            return new EmailContent(subject, html, text);
        }
    }
}
