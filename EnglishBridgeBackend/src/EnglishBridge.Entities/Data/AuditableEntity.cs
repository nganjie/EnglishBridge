namespace EnglishBridge.Entities.Data;

/// <summary>Entité dont la création et la dernière modification sont horodatées et attribuées.</summary>
public abstract class AuditableEntity : EntityBase
{
    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public Guid? UpdatedBy { get; set; }
}
