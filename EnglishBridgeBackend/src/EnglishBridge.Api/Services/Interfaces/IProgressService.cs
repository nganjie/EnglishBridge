using EnglishBridge.Models;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Progression de l'apprenant connecté : états des éléments (R10) et thème choisi (R4).</summary>
public interface IProgressService
{
    /// <summary>État de chaque élément validé d'un thème actif ; <c>content.not_found</c> sinon.</summary>
    Task<ApiResponse<ThemeProgressDto>> GetThemeAsync(Guid themeId, CancellationToken ct);

    /// <summary>Fait du thème et du niveau le thème en cours, jusqu'à épuisement.</summary>
    Task<ApiResponse<LearningFocusDto>> SetFocusAsync(SetFocusRequest request, CancellationToken ct);

    /// <summary>Revient au parcours automatique.</summary>
    Task<ApiResponse> ClearFocusAsync(CancellationToken ct);
}
