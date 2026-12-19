using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Challenges;

/// <summary>Nature d'un défi hebdomadaire (spec defis-hebdomadaires, DH1).</summary>
public enum ChallengeKind
{
    Conversation,
    Writing,
    Regularity,
}

/// <summary>
/// Défi de la semaine. <see cref="ScenarioId"/> (oral) ou <see cref="PromptId"/> (écrit) disent quelle page ouvrir ;
/// <see cref="Available"/> est faux quand l'IA n'est pas activée sur le serveur (DH7).
/// </summary>
public sealed record ChallengeDto(
    ChallengeKind Kind,
    string Title,
    string Instructions,
    int Target,
    int Progress,
    bool Completed,
    bool Available,
    CefrLevel Level,
    string? ScenarioId,
    string? PromptId);

public sealed record WeeklyChallengesDto(DateOnly WeekStart, DateOnly WeekEnd, int DaysLeft, IReadOnlyList<ChallengeDto> Challenges, int LastWeekCompleted);
