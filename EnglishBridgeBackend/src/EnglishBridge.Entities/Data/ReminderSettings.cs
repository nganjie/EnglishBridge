namespace EnglishBridge.Entities.Data;

/// <summary>Réglages des rappels d'un apprenant (spec rappels, N3, N4) ; une ligne au plus par apprenant.</summary>
public sealed class ReminderSettings
{
    public Guid UserId { get; init; }

    /// <summary>Rappel quotidien actif.</summary>
    public bool Enabled { get; set; }

    /// <summary>Heure locale du rappel (et du bilan du lundi).</summary>
    public TimeOnly Time { get; set; } = new(19, 0);

    /// <summary>Jours du rappel : un bit par jour, <c>1 &lt;&lt; (int)DayOfWeek</c>.</summary>
    public int DaysMask { get; set; } = 0b111_1111;

    /// <summary>Fuseau IANA du navigateur.</summary>
    public string TimeZone { get; set; } = "Europe/Paris";

    /// <summary>Bilan de la semaine envoyé le lundi (N8).</summary>
    public bool WeeklyReport { get; set; }

    /// <summary>Date locale du dernier rappel traité (envoyé ou sauté) : un par jour au plus.</summary>
    public DateOnly? LastReminderOn { get; set; }

    /// <summary>Date locale du dernier bilan traité.</summary>
    public DateOnly? LastReportOn { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
