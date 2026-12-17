using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface ILessonService
{
    /// <summary>Administration : mini-cours de tous statuts, filtrés par thème et niveau.</summary>
    Task<ApiResponse<IReadOnlyList<LessonDto>>> ListAsync(Guid? themeId, CefrLevel? level, CancellationToken ct);

    Task<ApiResponse<LessonDto>> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Titre unique par thème et niveau ; statut et source suivent l'acteur.</summary>
    Task<ApiResponse<LessonDto>> CreateAsync(SaveLessonRequest request, CancellationToken ct);

    Task<ApiResponse<LessonDto>> UpdateAsync(Guid id, SaveLessonRequest request, CancellationToken ct);

    Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>Vue apprenant : mini-cours validés d'un thème actif.</summary>
    Task<ApiResponse<IReadOnlyList<LessonDto>>> GetValidatedForThemeAsync(Guid themeId, CefrLevel? level, CancellationToken ct);
}
