namespace EnglishBridge.Models.Content;

public enum AuditAction
{
    Created,
    Updated,
    Deleted,

    /// <summary>Remise en place d'un contenu supprimé (annulation depuis le journal).</summary>
    Restored,
}
