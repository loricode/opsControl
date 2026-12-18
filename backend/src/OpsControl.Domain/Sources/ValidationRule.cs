using OpsControl.Domain.Common;

namespace OpsControl.Domain.Sources;

/// <summary>
/// Una regla de validación (R1–R5 de docs/requisitos.md) configurada para una fuente.
/// Aquí solo vive su configuración; el motor que la aplica fila por fila llega en el módulo 04.
/// </summary>
public sealed class ValidationRule : AuditableEntity
{
    private ValidationRule() { }

    public Guid DataSourceId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; } = true;

    internal static ValidationRule Create(Guid dataSourceId, string code, string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        return new ValidationRule { DataSourceId = dataSourceId, Code = code.Trim().ToUpperInvariant(), Description = description.Trim() };
    }

    // HU-08: el administrador activa o desactiva reglas por fuente
    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;
}
