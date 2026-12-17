using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IThemeService
{
    /// <summary>Le thème est placé en dernier dans son domaine.</summary>
    Task<ApiResponse<ThemeDto>> CreateAsync(CreateThemeRequest request, CancellationToken ct);

    /// <summary>Un autre domaine déplace le thème, placé en dernier dans ce domaine.</summary>
    Task<ApiResponse<ThemeDto>> UpdateAsync(Guid id, UpdateThemeRequest request, CancellationToken ct);

    /// <summary>Refusé (<c>content.not_empty</c>) tant que le thème contient des éléments ou des mini-cours.</summary>
    Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>La liste doit contenir exactement tous les thèmes du domaine.</summary>
    Task<ApiResponse> ReorderAsync(Guid domainId, ReorderRequest request, CancellationToken ct);
}
