using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Tests;

/// <summary>Test de niveau d'un niveau, pour l'apprenant connecté (spec tests-positionnement-niveau, P6 à P8).</summary>
/// <param name="ThemeCount">Thèmes qui ont des éléments validés à ce niveau.</param>
/// <param name="ValidatedThemes">Parmi eux, les thèmes validés (test réussi et assez d'éléments acquis).</param>
/// <param name="BelowStart">Niveau sous le niveau de départ : acquis d'office, sans test.</param>
/// <param name="Available">Tous les thèmes du niveau sont validés : le test est ouvert.</param>
/// <param name="InProgressId">Passage commencé, à reprendre.</param>
public sealed record LevelTestStatusDto(
    CefrLevel Level,
    int ThemeCount,
    int ValidatedThemes,
    bool BelowStart,
    bool Available,
    int? BestScore,
    bool Passed,
    Guid? InProgressId);

/// <summary>État d'une série de positionnement.</summary>
public enum PlacementStatus
{
    /// <summary>Jamais commencé.</summary>
    None,

    /// <summary>Un palier est en cours, ou le suivant reste à commencer.</summary>
    InProgress,

    /// <summary>Terminé : le niveau de départ a été fixé.</summary>
    Done,
}

/// <summary>Un palier du positionnement ; <see cref="Score"/> est null tant qu'il n'est pas terminé (ou s'il a été abandonné).</summary>
public sealed record PlacementStepDto(Guid AttemptId, CefrLevel Level, int? Score, bool Passed, bool Completed);

/// <summary>Dernière série de positionnement (P2, P4).</summary>
/// <param name="Available">Assez de contenu validé pour un premier palier.</param>
/// <param name="AttemptId">Palier en cours, à reprendre.</param>
/// <param name="Result">Niveau retenu, une fois la série terminée.</param>
public sealed record PlacementDto(
    bool Available,
    PlacementStatus Status,
    Guid? AttemptId,
    IReadOnlyList<PlacementStepDto> Steps,
    CefrLevel? Result);

/// <param name="Restart">Recommencer à zéro (le palier en cours est abandonné).</param>
public sealed record StartPlacementRequest(bool Restart = false);

/// <summary>Page « Tests » (P10).</summary>
public sealed record TestsOverviewDto(CefrLevel StartingLevel, PlacementDto Placement, IReadOnlyList<LevelTestStatusDto> Levels);
