using EnglishBridge.Models;
using EnglishBridge.Models.Settings;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Réglages de la plateforme modifiables depuis l'administration (spec acces-ia).</summary>
public interface IPlatformSettingsService
{
    /// <summary>Vrai si l'IA peut appeler l'API ; vrai tant que rien n'a été enregistré.</summary>
    Task<bool> IsAiAccessEnabledAsync(CancellationToken ct);

    Task<ApiResponse<PlatformSettingsDto>> GetAsync(CancellationToken ct);

    /// <summary>Valeurs en vigueur : celles de l'administration, sinon celles de la configuration du serveur.</summary>
    Task<PlatformLimits> GetLimitsAsync(CancellationToken ct);

    Task<ApiResponse<PublicSettingsDto>> GetPublicAsync(CancellationToken ct);

    /// <summary>Enregistre les réglages ; une valeur égale à celle de la configuration n'est pas retenue (elle la suivra).</summary>
    Task<ApiResponse<PlatformSettingsDto>> SaveLimitsAsync(SaveLimitsRequest request, CancellationToken ct);

    /// <summary>Coupe ou rétablit l'accès de l'IA, effectif dès sa requête suivante.</summary>
    Task<ApiResponse<PlatformSettingsDto>> SetAiAccessAsync(SetAiAccessRequest request, CancellationToken ct);
}
