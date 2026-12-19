using OpsControl.Domain.Incidents;

namespace OpsControl.Application.Incidents;

public interface IIncidentRepository
{
    /// <summary>Con su historial completo y lista para modificarse.</summary>
    Task<Incident?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Una página de la bandeja, sin historial, y cuántas cumplen los filtros en total.</summary>
    Task<(IReadOnlyList<Incident> Items, int Total)> SearchAsync(IncidentSearch search, CancellationToken cancellationToken);

    /// <summary>De estos pedidos, qué diferencias de conciliación tienen ya una incidencia sin cerrar.</summary>
    Task<IReadOnlySet<(string RuleCode, string Reference)>> ListActiveAsync(IReadOnlyCollection<string> references, CancellationToken cancellationToken);

    void AddRange(IEnumerable<Incident> incidents);
}
