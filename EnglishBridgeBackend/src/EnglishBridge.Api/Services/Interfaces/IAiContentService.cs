using EnglishBridge.Models;
using EnglishBridge.Models.Ai;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>
/// Vues et écritures propres au serveur MCP. L'IA voit tous les statuts, pour ne pas reproposer
/// ce qui attend ma vérification ou a été rejeté.
/// </summary>
public interface IAiContentService
{
    /// <summary>Tous les domaines et thèmes, avec compteurs par niveau et statut.</summary>
    Task<ApiResponse<IReadOnlyList<AiCatalogDomainDto>>> GetCatalogAsync(CancellationToken ct);

    /// <summary>Éléments et mini-cours d'un thème, tous statuts ; <c>content.not_found</c> si le thème n'existe pas.</summary>
    Task<ApiResponse<AiThemeContentDto>> GetThemeContentAsync(Guid themeId, CefrLevel? level, CancellationToken ct);

    /// <summary>Avancement de chaque thème à un niveau, dans l'ordre des domaines et des thèmes (spec charte-editoriale, CE4).</summary>
    Task<ApiResponse<IReadOnlyList<CoverageThemeDto>>> GetCoverageAsync(CefrLevel level, CancellationToken ct);

    /// <summary>Contenus rejetés, les plus récents d'abord, avec leur motif (spec charte-editoriale, CE5).</summary>
    Task<ApiResponse<IReadOnlyList<RejectionDto>>> ListRejectionsAsync(int? limit, CancellationToken ct);

    /// <summary>
    /// Ajout par lot (50 au plus), élément par élément : un doublon ou un élément invalide
    /// n'empêche pas la création des autres. Chaque élément passe par <see cref="IItemService.CreateAsync"/>.
    /// </summary>
    Task<ApiResponse<AddItemsReport>> AddItemsAsync(Guid themeId, AddItemsRequest request, CancellationToken ct);
}
