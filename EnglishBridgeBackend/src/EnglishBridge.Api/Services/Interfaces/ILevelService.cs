using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Niveaux de l'apprenant : tests de niveau et porte de la session du jour (spec tests-positionnement-niveau).</summary>
public interface ILevelService
{
    /// <summary>Page « Tests » : niveau de départ, positionnement, état de chaque niveau (P10).</summary>
    Task<ApiResponse<TestsOverviewDto>> GetOverviewAsync(CancellationToken ct);

    /// <summary>Reprend le test de niveau en cours, ou en compose un nouveau s'il est ouvert (P6, P7).</summary>
    Task<ApiResponse<TestAttemptDto>> StartLevelTestAsync(CefrLevel level, CancellationToken ct);

    /// <summary>État de chaque niveau, de A1 à C2.</summary>
    Task<IReadOnlyList<LevelTestStatusDto>> StatusesAsync(Guid userId, CancellationToken ct);

    /// <summary>Niveaux dont la session peut présenter des éléments nouveaux (P5, P9).</summary>
    Task<LevelGate> GateAsync(Guid userId, CancellationToken ct);

    /// <summary>Niveaux validés par un test de niveau réussi.</summary>
    Task<IReadOnlySet<CefrLevel>> ValidatedLevelsAsync(Guid userId, CancellationToken ct);
}

/// <summary>
/// Porte de la session : rien de nouveau sous le niveau de départ (P5), ni au-delà du premier niveau
/// non validé qui a du contenu (P9). <see cref="Frontier"/> est null quand tous les niveaux à contenu sont validés.
/// </summary>
public sealed record LevelGate(CefrLevel Start, CefrLevel? Frontier)
{
    public bool Allows(CefrLevel level) => level >= Start && (Frontier is not { } frontier || level <= frontier);
}
