using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>File de validation : le contenu de l'IA attend ma décision (spec serveur-mcp, M6 et M10).</summary>
public interface IReviewService
{
    /// <summary>Éléments et mini-cours « à vérifier » (ou rejetés), du plus récent au plus ancien, paginés.</summary>
    Task<ApiResponse<PaginatedResponse<ReviewEntryDto>>> ListAsync(ReviewQuery query, CancellationToken ct);

    /// <summary>Nombre de contenus « à vérifier », pour le badge de navigation.</summary>
    Task<ApiResponse<ReviewCountDto>> CountAsync(CancellationToken ct);

    /// <summary>Passe chaque ligne à « validé » ; une ligne refusée (version, statut) n'empêche pas les autres.</summary>
    Task<ApiResponse<ReviewReport>> ValidateAsync(ReviewSelection selection, CancellationToken ct);

    /// <summary>
    /// Valide d'un coup tout le contenu « à vérifier » qui répond aux filtres (nature, thème, niveau, type) ;
    /// le statut du filtre est ignoré. Une écriture concurrente annule tout : rien n'est validé (spec validation-globale).
    /// </summary>
    Task<ApiResponse<ValidateAllReport>> ValidateAllAsync(ReviewQuery filter, CancellationToken ct);

    /// <summary>Passe chaque ligne à « rejeté » ; le contenu reste en base et occupe sa place anti-doublon.</summary>
    Task<ApiResponse<ReviewReport>> RejectAsync(ReviewSelection selection, CancellationToken ct);
}
