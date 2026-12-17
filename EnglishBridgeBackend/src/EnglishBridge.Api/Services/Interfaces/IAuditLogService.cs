using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IAuditLogService
{
    /// <summary>Journal du plus récent au plus ancien, filtré et paginé (limite plafonnée à 100).</summary>
    Task<ApiResponse<PaginatedResponse<AuditLogEntryDto>>> ListAsync(AuditLogQuery query, CancellationToken ct);
}
