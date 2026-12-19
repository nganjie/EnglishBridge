using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Ressources d'immersion et mots gardés par l'apprenant (spec immersion).</summary>
public interface IImmersionService
{
    /// <summary>Ressources validées des thèmes actifs, pour l'apprenant (IM3).</summary>
    Task<ApiResponse<IReadOnlyList<ResourceSummaryDto>>> ListVisibleAsync(CefrLevel? level, Guid? themeId, CancellationToken ct);

    Task<ApiResponse<ResourceDto>> GetVisibleAsync(Guid id, CancellationToken ct);

    /// <summary>Toutes les ressources, pour l'administration et l'IA.</summary>
    Task<ApiResponse<IReadOnlyList<ResourceDto>>> ListAsync(ResourceQuery query, CancellationToken ct);

    Task<ApiResponse<ResourceDto>> GetAsync(Guid id, CancellationToken ct);

    Task<ApiResponse<ResourceDto>> CreateAsync(SaveResourceRequest request, CancellationToken ct);

    Task<ApiResponse<ResourceDto>> UpdateAsync(Guid id, SaveResourceRequest request, CancellationToken ct);

    Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>Mots gardés par l'apprenant ; ceux sans élément sont rattachés s'il en existe un depuis (IM6).</summary>
    Task<ApiResponse<IReadOnlyList<SavedWordDto>>> ListWordsAsync(CancellationToken ct);

    /// <summary>Garde un mot cliqué et, s'il correspond à un élément, met ses cartes en révision (IM5).</summary>
    Task<ApiResponse<SavedWordDto>> SaveWordAsync(SaveWordRequest request, CancellationToken ct);

    Task<ApiResponse> DeleteWordAsync(Guid id, CancellationToken ct);

    /// <summary>Mots les plus gardés, sans identifier les apprenants, pour que l'IA ajoute les éléments manquants (IM7).</summary>
    Task<ApiResponse<IReadOnlyList<FrequentSavedWordDto>>> FrequentWordsAsync(int? limit, CancellationToken ct);
}
