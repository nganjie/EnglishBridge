using EnglishBridge.Models;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Rappels par notification de l'apprenant connecté, et envoi planifié pour tous (spec rappels).</summary>
public interface IReminderService
{
    Task<ApiResponse<ReminderSettingsDto>> GetAsync(CancellationToken ct);

    Task<ApiResponse<ReminderSettingsDto>> UpdateAsync(UpdateReminderSettingsRequest request, CancellationToken ct);

    /// <summary>Abonne l'appareil ; un abonnement déjà connu change seulement de clés et d'apprenant.</summary>
    Task<ApiResponse<ReminderSettingsDto>> SubscribeAsync(SubscribeRequest request, CancellationToken ct);

    Task<ApiResponse<ReminderSettingsDto>> UnsubscribeAsync(string? endpoint, CancellationToken ct);

    /// <summary>Envoie une notification d'essai à tous les appareils de l'apprenant.</summary>
    Task<ApiResponse<PushTestDto>> SendTestAsync(CancellationToken ct);

    /// <summary>Envoie les rappels et bilans dus maintenant ; renvoie le nombre de notifications remises.</summary>
    Task<int> SendDueAsync(CancellationToken ct);
}
