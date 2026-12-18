namespace EnglishBridge.Models.Study;

/// <summary>Réglages des rappels et appareils abonnés (spec rappels, N3 à N5).</summary>
/// <param name="Available">Clés VAPID configurées sur le serveur : sans elles, pas de rappel.</param>
/// <param name="PublicKey">Clé publique VAPID, pour abonner le navigateur.</param>
/// <param name="Time">Heure locale, « HH:mm ».</param>
/// <param name="Days">Jours du rappel, 1 = lundi … 7 = dimanche.</param>
public sealed record ReminderSettingsDto(
    bool Available,
    string? PublicKey,
    bool Enabled,
    string Time,
    IReadOnlyList<int> Days,
    string TimeZone,
    bool WeeklyReport,
    IReadOnlyList<PushDeviceDto> Devices);

public sealed record PushDeviceDto(Guid Id, string Endpoint, string? UserAgent, DateTimeOffset CreatedAt);

public sealed record UpdateReminderSettingsRequest(bool Enabled, string? Time, IReadOnlyList<int>? Days, string? TimeZone, bool WeeklyReport);

public sealed record PushSubscriptionKeys(string? P256dh, string? Auth);

/// <summary>Abonnement tel que le navigateur le donne (<c>PushSubscription.toJSON()</c>).</summary>
public sealed record SubscribeRequest(string? Endpoint, PushSubscriptionKeys? Keys, string? UserAgent);

/// <summary>Résultat d'un essai : appareils joints.</summary>
public sealed record PushTestDto(int Delivered, int Devices);

public static class ReminderErrorCodes
{
    public const string InvalidRequest = "reminder.invalid_request";

    /// <summary>Clés VAPID absentes : les rappels sont désactivés sur ce serveur.</summary>
    public const string Unavailable = "reminder.unavailable";

    /// <summary>Aucun appareil abonné.</summary>
    public const string NoDevice = "reminder.no_device";
}
