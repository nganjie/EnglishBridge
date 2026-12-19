using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/audit-log")]
public sealed class AdminAuditLogController(IAuditLogService auditLogService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery(Name = "entity_type")] string? entityType,
        [FromQuery(Name = "entity_id")] Guid? entityId,
        [FromQuery(Name = "actor_type")] ActorType? actorType,
        CancellationToken ct,
        [FromQuery(Name = "offset")] int offset = 0,
        [FromQuery(Name = "limit")] int limit = 50)
        => (await auditLogService.ListAsync(new AuditLogQuery(entityType, entityId, actorType, offset, limit), ct)).ToActionResult();

    [HttpPost("{id:guid}/undo")]
    public async Task<IActionResult> Undo(Guid id, CancellationToken ct)
        => (await auditLogService.UndoAsync(id, ct)).ToActionResult();
}
