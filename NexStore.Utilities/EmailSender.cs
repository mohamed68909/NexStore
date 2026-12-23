using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Configuration;
using MimeKit;
using System;
using System.Threading.Tasks;

namespace NexStore.Utilities
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;

        public EmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
            var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
            var senderEmail = _configuration["EmailSettings:SenderEmail"] ?? "";
            var senderName = _configuration["EmailSettings:SenderName"] ?? "NexStore";
            var password = _configuration["EmailSettings:Password"] ?? "";

            // If SMTP settings are placeholders or not configured, log to console in dev mode
            if (string.IsNullOrEmpty(smtpHost) ||
                smtpHost.Contains("YOUR_") ||
                string.IsNullOrEmpty(senderEmail) ||
                senderEmail.Contains("YOUR_"))
            {
                Console.WriteLine($"[EMAIL SIMULATION] To: {email} | Subject: {subject} | Message: {htmlMessage}");
                return;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(senderName, senderEmail));
                message.To.Add(new MailboxAddress("", email));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder { HtmlBody = htmlMessage };
                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();
                await client.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.Auto);

                if (!string.IsNullOrEmpty(senderEmail) && !string.IsNullOrEmpty(password))
                {
                    await client.AuthenticateAsync(senderEmail, password);
                }

                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL FALLBACK] Could not send live email: {ex.Message}. Content was: {htmlMessage}");
            }
        }
    }
}
