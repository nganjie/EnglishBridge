using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IAuditLogService
{
    /// <summary>Journal du plus récent au plus ancien, filtré et paginé (limite plafonnée à 100).</summary>
    Task<ApiResponse<PaginatedResponse<AuditLogEntryDto>>> ListAsync(AuditLogQuery query, CancellationToken ct);

    /// <summary>
    /// Annule une écriture du journal, si c'est la dernière de son contenu : une création est supprimée,
    /// une suppression est remise en place, une modification retrouve ses valeurs d'avant. L'annulation est elle-même journalisée.
    /// </summary>
    Task<ApiResponse> UndoAsync(Guid entryId, CancellationToken ct);
}
