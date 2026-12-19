namespace EnglishBridge.Models.Settings;

/// <summary>Valeurs en vigueur des réglages de la plateforme (spec reglages-plateforme).</summary>
public sealed record PlatformLimits(
    int NewItemsPerDay,
    int MaxReviewsPerDay,
    string DefaultAccent,
    int DailyCorrections,
    int DailyConversationMessages);

/// <summary>Réglages de la plateforme vus par l'administrateur : en vigueur et par défaut (configuration du serveur).</summary>
public sealed record PlatformSettingsDto(bool AiAccessEnabled, DateTimeOffset? UpdatedAt, PlatformLimits Limits, PlatformLimits Defaults);

/// <summary>Réglages utiles à tous, sans connexion.</summary>
public sealed record PublicSettingsDto(string DefaultAccent);

public sealed record SetAiAccessRequest(bool? Enabled);

public sealed record SaveLimitsRequest(
    int? NewItemsPerDay,
    int? MaxReviewsPerDay,
    string? DefaultAccent,
    int? DailyCorrections,
    int? DailyConversationMessages);

public static class SettingsErrorCodes
{
    public const string InvalidRequest = "settings.invalid_request";
}

public static class Accents
{
    public const string British = "en-GB";
    public const string American = "en-US";

    public static bool IsKnown(string? accent) => accent is British or American;
}
