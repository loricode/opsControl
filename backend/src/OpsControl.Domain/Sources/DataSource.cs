using OpsControl.Domain.Common;

namespace OpsControl.Domain.Sources;

/// <summary>
/// Un sistema de origen que nos envía archivos: el ERP de ventas, el sistema de facturación…
/// El administrador las configura (HU-08); cada lote importado pertenece a una fuente.
/// </summary>
public sealed class DataSource : AuditableEntity
{
    private readonly List<ValidationRule> _rules = [];

    // EF Core necesita un constructor sin parámetros; es privado para que nadie cree fuentes a medias
    private DataSource() { }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public SourceKind Kind { get; private set; }
    public bool IsActive { get; private set; } = true;

    /// <summary>Reglas configuradas para esta fuente. Solo lectura hacia fuera: se cambian con métodos.</summary>
    public IReadOnlyCollection<ValidationRule> Rules => _rules.AsReadOnly();

    public static DataSource Create(string code, string name, SourceKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new DataSource
        {
            // El código se guarda en mayúsculas para que "ventas" y "VENTAS" sean la misma fuente
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Kind = kind,
        };
    }

    public ValidationRule AddRule(string code, string description)
    {
        var rule = ValidationRule.Create(Id, code, description);
        if (_rules.Exists(r => r.Code == rule.Code))
            throw new DomainException($"La regla {rule.Code} ya está configurada en la fuente {Code}.");

        _rules.Add(rule);
        return rule;
    }

    /// <summary>Cambia el nombre visible. El código no cambia nunca: los lotes y los reportes lo usan como referencia.</summary>
    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }

    // Una fuente con historia no se borra (la base lo impide con Restrict): se desactiva y deja de recibir archivos
    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
