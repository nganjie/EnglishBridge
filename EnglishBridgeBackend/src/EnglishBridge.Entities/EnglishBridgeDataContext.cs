using System.Text.Json;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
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
    TimeProvider? clock = null) : IdentityDbContext<User, Role, Guid>(options)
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


    public DbSet<ReviewCard> ReviewCards => Set<ReviewCard>();

    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();

    public DbSet<LearningFocus> LearningFocus => Set<LearningFocus>();

    public DbSet<Exercise> Exercises => Set<Exercise>();

    public DbSet<TestResult> TestResults => Set<TestResult>();

    public DbSet<LessonView> LessonViews => Set<LessonView>();

    public DbSet<ReminderSettings> ReminderSettings => Set<ReminderSettings>();

    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<Writing> Writings => Set<Writing>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<LearnerMistake> LearnerMistakes => Set<LearnerMistake>();

    public DbSet<ImmersionResource> ImmersionResources => Set<ImmersionResource>();

    public DbSet<SavedWord> SavedWords => Set<SavedWord>();

    public DbSet<PlatformSettings> PlatformSettings => Set<PlatformSettings>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var deleted = PrepareAudit();
        var count = base.SaveChanges(acceptAllChangesOnSuccess);
        Forget(deleted);
        return count;
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var deleted = PrepareAudit();
        var count = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        Forget(deleted);
        return count;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity d'abord : ses tables sont ensuite renommées par les configurations du projet.
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(EnglishBridgeDataContext).Assembly);
    }

    /// <summary>
    /// Une entité supprimée logiquement n'est plus suivie, comme après une vraie suppression :
    /// elle ne retient plus son parent (qu'on peut alors supprimer à son tour).
    /// </summary>
    private void Forget(List<ContentEntity> deleted)
    {
        foreach (var entity in deleted)
        {
            Entry(entity).State = EntityState.Detached;
        }
    }

    /// <summary>Renvoie les entités de contenu supprimées logiquement par cet enregistrement.</summary>
    private List<ContentEntity> PrepareAudit()
    {
        var now = clock.GetUtcNow();
        var actorType = actor?.ActorType ?? ActorType.System;
        var actorId = actor?.ActorId;
        var journal = new List<AuditLogEntry>();
        var softDeleted = new List<ContentEntity>();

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
                softDeleted.Add(content);
            }
            else if (entry.Entity is ContentEntity restored && restored.DeletedAt is null
                     && entry.Property(nameof(ContentEntity.DeletedAt)).OriginalValue is not null)
            {
                action = AuditAction.Restored;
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
                    Before = action is AuditAction.Created or AuditAction.Restored ? null : Snapshot(entry, original: true),
                    After = action == AuditAction.Deleted ? null : Snapshot(entry, original: false),
                });
            }
        }

        AuditLog.AddRange(journal);
        return softDeleted;
    }

    /// <summary>
    /// Remet sur un contenu suivi les valeurs d'un instantané du journal (« before » d'une modification).
    /// Les propriétés absentes de l'instantané ne changent pas.
    /// </summary>
    public void RestoreSnapshot(ContentEntity entity, string snapshot)
    {
        ArgumentNullException.ThrowIfNull(entity);
        using var document = JsonDocument.Parse(snapshot);
        var entry = Entry(entity);
        foreach (var property in entry.Properties)
        {
            var name = property.Metadata.Name;
            if (name == nameof(EntityBase.Id) || NonAuditedProperties.Contains(name) || property.Metadata.IsShadowProperty()
                || !document.RootElement.TryGetProperty(JsonNamingPolicy.SnakeCaseLower.ConvertName(name), out var value))
            {
                continue;
            }

            property.CurrentValue = value.Deserialize(property.Metadata.ClrType, AuditJsonOptions);
        }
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
