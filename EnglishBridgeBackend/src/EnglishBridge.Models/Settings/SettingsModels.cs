namespace EnglishBridge.Models.Settings;

/// <summary>Réglages de la plateforme vus par l'administrateur.</summary>
public sealed record PlatformSettingsDto(bool AiAccessEnabled, DateTimeOffset? UpdatedAt);

public sealed record SetAiAccessRequest(bool? Enabled);

public static class SettingsErrorCodes
{
    public const string InvalidRequest = "settings.invalid_request";
}
