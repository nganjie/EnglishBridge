using EnglishBridge.Models;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Tableau de bord de l'apprenant connecté (spec tableau-de-bord). <c>timeZone</c> : fuseau IANA du navigateur.</summary>
public interface IDashboardService
{
    Task<ApiResponse<DashboardDto>> GetDashboardAsync(string? timeZone, CancellationToken ct);

    /// <summary>Tableau de bord d'un apprenant donné (rappels, spec rappels, N7 et N8).</summary>
    Task<DashboardDto> ForUserAsync(Guid userId, string? timeZone, CancellationToken ct);

    Task<ApiResponse<ProgressSummaryDto>> GetSummaryAsync(string? timeZone, CancellationToken ct);

    Task<ApiResponse<IReadOnlyList<DomainProgressDto>>> GetDomainsAsync(CancellationToken ct);

    Task<ApiResponse<IReadOnlyList<WeakItemDto>>> GetWeakItemsAsync(string? timeZone, CancellationToken ct);
}
