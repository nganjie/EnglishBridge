namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Envoi d'e-mails transactionnels (spec mot-de-passe-oublie).</summary>
public interface IEmailService
{
    /// <summary>Faux tant que le serveur SMTP n'est pas configuré.</summary>
    bool IsConfigured { get; }

    /// <summary>Envoie un e-mail en texte brut ; lève une exception si l'envoi échoue.</summary>
    Task SendAsync(string recipient, string subject, string body, CancellationToken ct);
}
