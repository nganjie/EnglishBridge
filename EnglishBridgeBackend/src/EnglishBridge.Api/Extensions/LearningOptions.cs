namespace EnglishBridge.Api.Extensions;

/// <summary>Réglages de la révision (section « Learning », spec revision-fsrs R5 et R10).</summary>
public sealed class LearningOptions
{
    public const string SectionName = "Learning";

    /// <summary>Éléments nouveaux présentés au plus par jour.</summary>
    public int NewItemsPerDay { get; set; } = 10;

    /// <summary>Révisions (cartes en Review) au plus par jour ; une absence ne crée pas de rattrapage au-delà.</summary>
    public int MaxReviewsPerDay { get; set; } = 100;

    /// <summary>Accent de lecture par défaut (« en-GB » ou « en-US ») ; modifiable dans Administration > Réglages.</summary>
    public string DefaultAccent { get; set; } = "en-GB";

    /// <summary>Stabilité, en jours, à partir de laquelle un élément est acquis.</summary>
    public double AcquiredDays { get; set; } = 7;

    /// <summary>Stabilité, en jours, à partir de laquelle un élément est maîtrisé.</summary>
    public double MasteredDays { get; set; } = 30;

    /// <summary>Cartes au plus dans une séance de révision à la demande.</summary>
    public int PracticeCards { get; set; } = 20;

    /// <summary>Fenêtre, en jours, des erreurs récentes.</summary>
    public int MistakesDays { get; set; } = 14;
}
