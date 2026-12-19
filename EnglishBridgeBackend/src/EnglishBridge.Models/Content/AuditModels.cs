using System.Text.Json;

namespace EnglishBridge.Models.Content;

public sealed record AuditLogEntryDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    ActorType ActorType,
    Guid? ActorId,
    string EntityType,
    Guid EntityId,
    AuditAction Action,
    JsonElement? Before,
    JsonElement? After,
    bool CanUndo = false);

public sealed record AuditLogQuery(
    string? EntityType = null,
    Guid? EntityId = null,
    ActorType? ActorType = null,
    int Offset = 0,
    int Limit = 50);
