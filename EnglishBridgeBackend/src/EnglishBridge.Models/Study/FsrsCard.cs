namespace EnglishBridge.Models.Study;

/// <summary>
/// État d'une carte tel que FSRS le lit et l'écrit. Une carte neuve est en Learning, étape 0,
/// sans stabilité ni difficulté.
/// </summary>
public sealed record FsrsCard(
    CardState State,
    int? Step,
    double? Stability,
    double? Difficulty,
    DateTimeOffset Due,
    DateTimeOffset? LastReview)
{
    public static FsrsCard New(DateTimeOffset due) => new(CardState.Learning, 0, null, null, due, null);
}
