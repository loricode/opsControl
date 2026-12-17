namespace OpsControl.Domain.Common;

/// <summary>
/// Entidad con trazabilidad: cuándo se creó y cuándo se modificó por última vez.
/// La infraestructura rellena estas fechas automáticamente al guardar.
/// </summary>
public abstract class AuditableEntity : Entity
{
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
