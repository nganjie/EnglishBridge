namespace EnglishBridge.Entities.Data;

/// <summary>
/// Base de toutes les entités. L'identifiant est un UUID v7, généré côté application :
/// ordonné dans le temps, il garde les index de clé primaire compacts (docs/DATABASE.md).
/// </summary>
public abstract class EntityBase
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
