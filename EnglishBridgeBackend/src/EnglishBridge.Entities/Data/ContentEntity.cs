namespace EnglishBridge.Entities.Data;

/// <summary>
/// Contenu pédagogique : suppression logique, jeton de concurrence et journal de chaque écriture.
/// Supprimer l'entité (Remove) renseigne <see cref="DeletedAt"/> au lieu d'effacer la ligne.
/// </summary>
public abstract class ContentEntity : AuditableEntity
{
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>Motif du dernier rejet, lu par l'IA pour ne pas répéter l'erreur (spec charte-editoriale, CE5).</summary>
    public string? RejectionReason { get; set; }

    /// <summary>Colonne système « xmin » de PostgreSQL, changée à chaque écriture de la ligne.</summary>
    public uint Version { get; set; }
}
