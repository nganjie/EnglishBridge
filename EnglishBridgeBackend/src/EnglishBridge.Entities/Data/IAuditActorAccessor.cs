using EnglishBridge.Models.Content;

namespace EnglishBridge.Entities.Data;

/// <summary>
/// Auteur des écritures en cours, inscrit dans les colonnes d'audit et le journal.
/// Fourni par l'API (service de l'utilisateur courant) ; sans lui, l'acteur est <see cref="ActorType.System"/>.
/// </summary>
public interface IAuditActorAccessor
{
    ActorType ActorType { get; }

    Guid? ActorId { get; }
}
