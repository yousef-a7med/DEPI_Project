using Hospital.BLL.Service.Abstraction;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Hospital.BLL.Service.Implementation
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings settings;

        public EmailService(IOptions<EmailSettings> options)
        {
            settings = options.Value;
        }

        public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(settings.Host))
            {
                throw new InvalidOperationException("Email host is not configured.");
            }

            var fromAddress = string.IsNullOrWhiteSpace(settings.From) ? settings.UserName : settings.From;
            if (string.IsNullOrWhiteSpace(fromAddress))
            {
                throw new InvalidOperationException("Email from address is not configured.");
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings.DisplayName, fromAddress));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(settings.Host, settings.Port, settings.SecureSocket, cancellationToken);

            if (!string.IsNullOrWhiteSpace(settings.UserName) && !string.IsNullOrWhiteSpace(settings.Password))
            {
                await client.AuthenticateAsync(settings.UserName, settings.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
    }
}
