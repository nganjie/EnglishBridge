using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IItemService
{
    /// <summary>Administration : tous statuts, filtres et pagination (limite plafonnée à 100).</summary>
    Task<ApiResponse<PaginatedResponse<ItemDto>>> ListAsync(ItemQuery query, CancellationToken ct);

    Task<ApiResponse<ItemDto>> GetAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Refus <c>content.duplicate</c> si le thème contient déjà ce texte (normalisé) pour ce type :
    /// l'élément existant est renvoyé dans <c>data</c>. Statut et source suivent l'acteur.
    /// </summary>
    Task<ApiResponse<ItemDto>> CreateAsync(SaveItemRequest request, CancellationToken ct);

    /// <summary>Exige la version lue ; les exemples sont remplacés en bloc.</summary>
    Task<ApiResponse<ItemDto>> UpdateAsync(Guid id, SaveItemRequest request, CancellationToken ct);

    Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>Vue apprenant : éléments validés d'un thème actif, éventuellement d'un seul niveau.</summary>
    Task<ApiResponse<IReadOnlyList<ItemDto>>> GetValidatedForThemeAsync(Guid themeId, CefrLevel? level, CancellationToken ct);
}
