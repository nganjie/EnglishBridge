using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Study;

/// <summary>Place d'un niveau CECRL dans la progression de l'apprenant (spec tableau-de-bord, T7).</summary>
public enum LevelStatus
{
    Upcoming,
    InProgress,
    Acquired,
}

/// <param name="ItemCount">Éléments validés du niveau.</param>
/// <param name="AcquiredCount">Éléments acquis ou maîtrisés.</param>
/// <param name="SeenCount">Éléments déjà vus (au moins une carte).</param>
public sealed record LevelCount(CefrLevel Level, int ItemCount, int AcquiredCount, int SeenCount);

public sealed record LevelProgressDto(CefrLevel Level, int ItemCount, int AcquiredCount, int Percent, LevelStatus Status);

/// <param name="NextLevelPercent">Part des éléments du niveau suivant déjà acquis ; 0 sans niveau suivant.</param>
public sealed record LevelStanding(CefrLevel CurrentLevel, CefrLevel? NextLevel, int NextLevelPercent, IReadOnlyList<LevelProgressDto> Levels);

public sealed record DayCountDto(DateOnly Date, int Count);

/// <param name="CardsReviewed">Réponses de session.</param>
/// <param name="SuccessRate">Part des réponses de session autres que « À revoir » ; null sans réponse.</param>
/// <param name="NewItems">Éléments vus pour la première fois.</param>
public sealed record PeriodStatsDto(int CardsReviewed, int? SuccessRate, int NewItems, int StudySeconds);

/// <summary>Répartition des éléments validés, sans chevauchement : un élément vu dont une carte est due est « à revoir ».</summary>
public sealed record WordCountsDto(int Mastered, int Acquired, int Learning, int Due, int New);

public sealed record WeakItemDto(
    Guid ItemId,
    string English,
    string French,
    Guid ThemeId,
    string ThemeName,
    CefrLevel Level,
    int Errors,
    int Lapses,
    MasteryState State);

/// <param name="Answers">Réponses aux cartes, toutes origines.</param>
/// <param name="NewlyAcquired">Éléments devenus acquis pendant la semaine et encore acquis.</param>
/// <param name="DaysStudied">Jours avec au moins une activité, sur 7.</param>
/// <param name="FocusItems">Les premiers points faibles, à travailler.</param>
public sealed record WeekSummaryDto(int Answers, int NewItems, int NewlyAcquired, int StudySeconds, int DaysStudied, IReadOnlyList<WeakItemDto> FocusItems);

/// <param name="StudiedToday">Vrai si l'apprenant a déjà une activité aujourd'hui.</param>
/// <param name="Current">Les 30 derniers jours, aujourd'hui compris.</param>
/// <param name="Previous">Les 30 jours d'avant.</param>
/// <param name="QuizAverage">Note moyenne des mini-quiz terminés sur 30 jours ; null sans mini-quiz.</param>
/// <param name="CardsPerDay">Réponses de session par jour, 30 jours.</param>
/// <param name="Activity">Activité par jour sur 12 semaines, à partir d'un lundi.</param>
public sealed record DashboardDto(
    int CurrentStreak,
    int RecordStreak,
    bool StudiedToday,
    LevelStanding Standing,
    WeekSummaryDto Week,
    PeriodStatsDto Current,
    PeriodStatsDto Previous,
    int? QuizAverage,
    IReadOnlyList<DayCountDto> CardsPerDay,
    IReadOnlyList<DayCountDto> Activity,
    WordCountsDto Words);

/// <summary>Résumé pour le bandeau de l'accueil.</summary>
public sealed record ProgressSummaryDto(int CurrentStreak, bool StudiedToday, int AcquiredItems);

/// <param name="Levels">Niveaux où le thème a du contenu validé.</param>
/// <param name="ValidatedLevels">Niveaux validés : test réussi et assez d'éléments acquis.</param>
/// <param name="NextLevel">Premier niveau non validé, sinon le plus haut : celui qu'ouvre un clic.</param>
public sealed record ThemeProgressSummaryDto(
    Guid ThemeId,
    string Name,
    int ItemCount,
    int AcquiredCount,
    int Percent,
    IReadOnlyList<CefrLevel> Levels,
    IReadOnlyList<CefrLevel> ValidatedLevels,
    CefrLevel? NextLevel);

/// <param name="ValidatedThemes">Thèmes validés à au moins un niveau.</param>
public sealed record DomainProgressDto(
    Guid DomainId,
    string Name,
    int ItemCount,
    int AcquiredCount,
    int Percent,
    int ValidatedThemes,
    IReadOnlyList<ThemeProgressSummaryDto> Themes);

/// <summary>Une réponse à une carte, pour retrouver quand un élément est devenu acquis.</summary>
public sealed record CardAnswer(Guid CardId, Guid ItemId, DateTimeOffset At, double StabilityAfter);
