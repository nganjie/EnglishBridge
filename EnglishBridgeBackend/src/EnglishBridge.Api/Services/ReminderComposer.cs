namespace EnglishBridge.Api.Services;

/// <summary>Contenu d'une notification : titre, texte, page ouverte au clic, et étiquette qui remplace la précédente du même genre.</summary>
public sealed record PushMessage(string Title, string Body, string Url, string Tag);

/// <summary>Textes des notifications (spec rappels, N7, N8).</summary>
public static class ReminderComposer
{
    public const string SessionUrl = "/session";
    public const string ProgressUrl = "/progression";

    /// <summary>Rappel quotidien ; rien quand il n'y a ni carte à réviser ni élément nouveau (N6).</summary>
    public static PushMessage? Reminder(int due, int newRemaining, int streak)
    {
        if (due <= 0 && newRemaining <= 0)
        {
            return null;
        }

        var parts = new List<string>();
        if (due > 0)
        {
            parts.Add(Count(due, "carte à réviser", "cartes à réviser"));
        }

        if (newRemaining > 0)
        {
            parts.Add(Count(newRemaining, "mot nouveau", "mots nouveaux"));
        }

        var body = string.Join(" et ", parts);
        if (streak > 0)
        {
            body += $" — garde ta série de {Count(streak, "jour", "jours")}";
        }

        return new PushMessage("C'est l'heure de ta session", body, SessionUrl, "reminder");
    }

    /// <summary>Bilan de la semaine ; rien quand la semaine est vide (N8).</summary>
    public static PushMessage? Report(int daysStudied, int newlyAcquired)
        => daysStudied <= 0
            ? null
            : new PushMessage(
                "Ton bilan de la semaine",
                $"{Count(daysStudied, "jour d'étude", "jours d'étude")}, {Count(newlyAcquired, "mot acquis", "mots acquis")}",
                ProgressUrl,
                "weekly-report");

    /// <summary>Notification d'essai envoyée depuis le profil.</summary>
    public static PushMessage Test()
        => new("Les rappels sont prêts", "Tu recevras tes rappels sur cet appareil.", SessionUrl, "test");

    private static string Count(int value, string singular, string plural)
        => $"{value} {(value > 1 ? plural : singular)}";
}
