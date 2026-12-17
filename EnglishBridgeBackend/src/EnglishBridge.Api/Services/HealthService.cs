using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Models;

namespace EnglishBridge.Api.Services;

public sealed class HealthService(EnglishBridgeDataContext db) : IHealthService
{
    public async Task<ApiResponse<HealthDto>> CheckAsync(CancellationToken ct)
    {
        var database = await db.Database.CanConnectAsync(ct);

        return database
            ? ApiResponse<HealthDto>.Ok(new HealthDto("healthy", Database: true))
            : ApiResponse<HealthDto>.Fail("health.database_unreachable", data: new HealthDto("unhealthy", Database: false));
    }
}
