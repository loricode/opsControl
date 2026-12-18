using OpsControl.Domain.Incidents;

namespace OpsControl.Application.Incidents;

public interface IIncidentRepository
{
    /// <summary>Con su historial completo y lista para modificarse.</summary>
    Task<Incident?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Las más urgentes primero y, a igual prioridad, las más antiguas. Sin historial.</summary>
    Task<IReadOnlyList<Incident>> ListAsync(IncidentStatus? status, string? assignedTo, CancellationToken cancellationToken);

    /// <summary>De estos pedidos, qué diferencias de conciliación tienen ya una incidencia sin cerrar.</summary>
    Task<IReadOnlySet<(string RuleCode, string Reference)>> ListActiveAsync(IReadOnlyCollection<string> references, CancellationToken cancellationToken);

    void AddRange(IEnumerable<Incident> incidents);
}
