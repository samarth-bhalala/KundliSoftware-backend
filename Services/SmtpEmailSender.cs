using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace KundliSoftware.Services;

public sealed class SmtpEmailSender(IConfiguration config)
{
    public async Task SendAsync(string recipient, string subject, string body, CancellationToken ct)
    {
        var from = config["Smtp:From"] ?? throw new InvalidOperationException("Smtp:From is required.");
        var host = config["Smtp:Host"] ?? throw new InvalidOperationException("Smtp:Host is required.");
        var username = config["Smtp:Username"] ?? throw new InvalidOperationException("Smtp:Username is required.");
        var password = config["Smtp:Password"] ?? throw new InvalidOperationException("Smtp:Password is required.");
        if (!int.TryParse(config["Smtp:Port"], out var port))
        {
            throw new InvalidOperationException("Smtp:Port must be a valid port number.");
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(host, port, SecureSocketOptions.StartTls, ct);
        await smtp.AuthenticateAsync(username, password, ct);
        await smtp.SendAsync(message, ct);
        await smtp.DisconnectAsync(true, ct);
    }
}
