using EnglishBridge.Models;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Test de positionnement par paliers (spec tests-positionnement-niveau, P1 à P5).</summary>
public interface IPlacementService
{
    Task<ApiResponse<PlacementDto>> GetAsync(CancellationToken ct);

    /// <summary>Reprend le palier en cours, commence le suivant, ou recommence une série (A1 d'abord).</summary>
    Task<ApiResponse<PlacementDto>> StartAsync(StartPlacementRequest request, CancellationToken ct);

    /// <summary>Dernière série de l'apprenant.</summary>
    Task<PlacementDto> StateAsync(Guid userId, CancellationToken ct);

    /// <summary>Après la fin d'un palier : si la série est terminée, le niveau retenu devient le niveau de départ (P4).</summary>
    Task SettleAsync(Guid userId, CancellationToken ct);
}
