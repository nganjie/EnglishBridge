using System.Text.Json;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace EnglishBridge.Entities;

/// <summary>
/// Contexte de la base. Chaque enregistrement horodate et attribue les entités auditées,
/// transforme la suppression d'un contenu en suppression logique et écrit le journal
/// des actions dans la même transaction.
/// </summary>
public sealed class EnglishBridgeDataContext(
    DbContextOptions<EnglishBridgeDataContext> options,
    IAuditActorAccessor? actor = null,
    TimeProvider? clock = null) : DbContext(options)
{
    private static readonly JsonSerializerOptions AuditJsonOptions = CreateAuditJsonOptions();

    private static readonly HashSet<string> NonAuditedProperties =
    [
        nameof(AuditableEntity.CreatedAt),
        nameof(AuditableEntity.UpdatedAt),
        nameof(AuditableEntity.CreatedBy),
        nameof(AuditableEntity.UpdatedBy),
        nameof(ContentEntity.DeletedAt),
        nameof(ContentEntity.Version),
    ];

    private readonly TimeProvider clock = clock ?? TimeProvider.System;

    public DbSet<Domain> Domains => Set<Domain>();

    public DbSet<Theme> Themes => Set<Theme>();

    public DbSet<Item> Items => Set<Item>();

    public DbSet<Lesson> Lessons => Set<Lesson>();

    public DbSet<AuditLogEntry> AuditLog => Set<AuditLogEntry>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareAudit();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PrepareAudit();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(EnglishBridgeDataContext).Assembly);

    private void PrepareAudit()
    {
        var now = clock.GetUtcNow();
        var actorType = actor?.ActorType ?? ActorType.System;
        var actorId = actor?.ActorId;
        var journal = new List<AuditLogEntry>();

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>().ToList())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            if (entry.State == EntityState.Deleted && entry.Entity is ContentEntity deleted)
            {
                entry.State = EntityState.Modified;
                deleted.DeletedAt = now;
            }

            var action = AuditAction.Updated;
            if (entry.State == EntityState.Added)
            {
                action = AuditAction.Created;
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy = actorId;
            }
            else if (entry.Entity is ContentEntity content && content.DeletedAt is not null
                     && entry.Property(nameof(ContentEntity.DeletedAt)).OriginalValue is null)
            {
                action = AuditAction.Deleted;
            }

            entry.Entity.UpdatedAt = now;
            entry.Entity.UpdatedBy = actorId;

            if (entry.Entity is ContentEntity)
            {
                journal.Add(new AuditLogEntry
                {
                    OccurredAt = now,
                    ActorType = actorType,
                    ActorId = actorId,
                    EntityType = entry.Metadata.ClrType.Name,
                    EntityId = entry.Entity.Id,
                    Action = action,
                    Before = action == AuditAction.Created ? null : Snapshot(entry, original: true),
                    After = action == AuditAction.Deleted ? null : Snapshot(entry, original: false),
                });
            }
        }

        AuditLog.AddRange(journal);
    }

    private static string Snapshot(EntityEntry entry, bool original)
    {
        var values = new SortedDictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in entry.Properties)
        {
            var name = property.Metadata.Name;
            if (NonAuditedProperties.Contains(name) || property.Metadata.IsShadowProperty())
            {
                continue;
            }

            values[JsonNamingPolicy.SnakeCaseLower.ConvertName(name)] = original ? property.OriginalValue : property.CurrentValue;
        }

        return JsonSerializer.Serialize(values, AuditJsonOptions);
    }

    private static JsonSerializerOptions CreateAuditJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        };
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
