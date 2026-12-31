using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EnglishBridge.Api.Services;

/// <summary>Envoi par SMTP avec MailKit : STARTTLS sur le port 587, connexion chiffrée sur le port 465.</summary>
public sealed class SmtpEmailService(IOptions<EmailOptions> options) : IEmailService
{
    private readonly EmailOptions settings = options.Value;

    public bool IsConfigured => settings.IsConfigured;

    public async Task SendAsync(string recipient, string subject, string body, CancellationToken ct)
    {
        if (settings.Host is not { Length: > 0 } host || settings.From is not { Length: > 0 } from)
        {
            throw new InvalidOperationException("L'envoi d'e-mails n'est pas configuré (Email:Host, Email:From).");
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, from));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient();
        var security = settings.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;
        await client.ConnectAsync(host, settings.Port, security, ct);
        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            await client.AuthenticateAsync(settings.Username, settings.Password ?? string.Empty, ct);
        }

        await client.SendAsync(new SendRequest(message), ct);
        await client.DisconnectAsync(true, ct);
    }
}
