using System.Collections.Concurrent;
using EnglishBridge.Api.Services.Interfaces;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>Remplace l'envoi SMTP dans les tests : garde les e-mails envoyés au lieu de les expédier.</summary>
public sealed class FakeEmailService : IEmailService
{
    public sealed record SentEmail(string Recipient, string Subject, string Body);

    public ConcurrentQueue<SentEmail> Sent { get; } = new();

    public bool IsConfigured { get; set; } = true;

    public Task SendAsync(string recipient, string subject, string body, CancellationToken ct)
    {
        Sent.Enqueue(new SentEmail(recipient, subject, body));
        return Task.CompletedTask;
    }
}
