using RideVasil.Services.Email;

namespace RideVasil.Tests.Email
{
    // Unit tests for EmailTemplates. The important part is SECURITY: names and admin messages are
    // typed by people, so they must be HTML-encoded before going into the HTML email. Otherwise a
    // name like <a href="evil">click</a> would become a real link in someone's inbox (HTML injection).
    public class EmailTemplatesTests
    {
        private const string Link = "http://localhost:5173/confirm-email?token=ABC123";

        [Fact]
        public void The_confirmation_email_has_the_name_link_and_both_versions()
        {
            var email = EmailTemplates.ConfirmEmail("Ana", Link);

            Assert.Equal("Confirm your email for Ride Fixer", email.Subject);
            Assert.Contains("Hi Ana,", email.Html);
            Assert.Contains($"href=\"{Link}\"", email.Html);
            Assert.Contains("Hi Ana,", email.Text);
            Assert.Contains(Link, email.Text);         // the plain-text version has the link too
        }

        [Fact]
        public void The_reset_email_says_the_link_expires_in_1_hour()
        {
            var email = EmailTemplates.ResetPassword("Ana", Link);

            Assert.Equal("Reset your Ride Fixer password", email.Subject);
            Assert.Contains("expires in 1 hour", email.Html);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void A_missing_name_becomes_there(string name)
        {
            Assert.Contains("Hi there,", EmailTemplates.ConfirmEmail(name, Link).Html);
        }

        [Fact]
        public void A_name_with_html_is_shown_as_text_not_run_as_html()
        {
            var email = EmailTemplates.ConfirmEmail("<script>alert(1)</script>", Link);

            Assert.DoesNotContain("<script>", email.Html);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", email.Html);
        }

        [Fact]
        public void An_admin_message_with_html_cant_inject_links()
        {
            var email = EmailTemplates.AdminMessage("Ana", "Click <a href=\"https://evil.example\">here</a> & win", Link);

            Assert.Equal("A message from Ride Fixer", email.Subject);
            Assert.DoesNotContain("href=\"https://evil.example\"", email.Html);
            Assert.Contains("Click &lt;a href=&quot;https://evil.example&quot;&gt;here&lt;/a&gt; &amp; win", email.Html);
            // the plain-text version is never rendered as HTML, so it keeps the text as typed
            Assert.Contains("Click <a href=\"https://evil.example\">here</a> & win", email.Text);
        }

        [Fact]
        public void A_link_with_quotes_cant_break_out_of_the_href()
        {
            var email = EmailTemplates.ConfirmEmail("Ana", "http://localhost:5173/x\" onclick=\"steal()");

            Assert.DoesNotContain("\" onclick=\"", email.Html);
        }
    }
}
