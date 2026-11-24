using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Configuration;

namespace Website.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendVerificationCodeAsync(string toEmail, string code)
        {
            var smtpSettings = _configuration.GetSection("Smtp");

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress("ComputerWorld", smtpSettings["FromEmail"]));
            email.To.Add(MailboxAddress.Parse(toEmail));
            email.Subject = "Код подтверждения";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"
                    <div style='font-family: sans-serif; padding: 20px;'>
                        <h2 style='color: #00BFC2;'>ComputerWorld</h2>
                        <p>Ваш код подтверждения:</p>
                        <h1 style='background: #f0f0f0; padding: 10px; display: inline-block; border-radius: 5px;'>{code}</h1>
                        <p style='color: #666; font-size: 12px;'>Код действителен 10 минут.</p>
                    </div>",
                TextBody = $"Ваш код подтверждения: {code}"
            };

            email.Body = bodyBuilder.ToMessageBody();

            using var smtp = new SmtpClient();

            try
            {
                System.Diagnostics.Debug.WriteLine("Connecting to Yandex SMTP...");

                await smtp.ConnectAsync("smtp.yandex.ru", 465, SecureSocketOptions.SslOnConnect);

                System.Diagnostics.Debug.WriteLine("Authenticating...");

                var user = smtpSettings["Username"];
                var pass = smtpSettings["Password"];

                await smtp.AuthenticateAsync(user, pass);

                System.Diagnostics.Debug.WriteLine("Sending email...");

                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);

                System.Diagnostics.Debug.WriteLine("Email sent successfully!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SMTP ERROR: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Inner: {ex.InnerException?.Message}");
                throw;
            }
        }
    }
}