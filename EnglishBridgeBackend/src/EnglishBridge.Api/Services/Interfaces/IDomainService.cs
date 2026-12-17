using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IDomainService
{
    /// <summary>Vue apprenant : domaines et thèmes actifs, nombre d'éléments validés par niveau.</summary>
    Task<ApiResponse<IReadOnlyList<CatalogDomainDto>>> GetCatalogAsync(CancellationToken ct);

    /// <summary>Vue administration : tous les domaines et thèmes, avec leurs compteurs.</summary>
    Task<ApiResponse<IReadOnlyList<DomainTreeDto>>> GetTreeAsync(CancellationToken ct);

    Task<ApiResponse<DomainTreeDto>> CreateAsync(CreateDomainRequest request, CancellationToken ct);

    Task<ApiResponse<DomainTreeDto>> UpdateAsync(Guid id, UpdateDomainRequest request, CancellationToken ct);

    /// <summary>Refusé (<c>content.not_empty</c>) tant que le domaine contient des thèmes.</summary>
    Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>La liste doit contenir exactement tous les domaines.</summary>
    Task<ApiResponse> ReorderAsync(ReorderRequest request, CancellationToken ct);
}
