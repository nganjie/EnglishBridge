using EnglishBridge.Models;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IHealthService
{
    /// <summary>Vérifie que l'API peut joindre la base de données.</summary>
    Task<ApiResponse<HealthDto>> CheckAsync(CancellationToken ct);
}
