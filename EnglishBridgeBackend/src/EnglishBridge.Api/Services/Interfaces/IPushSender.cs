using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Résultat de l'envoi d'une notification à un appareil.</summary>
public enum PushDelivery
{
    Delivered,

    /// <summary>L'abonnement n'existe plus chez le service push (404 ou 410) : à supprimer (N5).</summary>
    Gone,

    Failed,
}

/// <summary>Envoi d'une notification Web Push à un appareil abonné (spec rappels, N1, N9).</summary>
public interface IPushSender
{
    Task<PushDelivery> SendAsync(PushSubscription subscription, PushMessage message, CancellationToken ct);
}
