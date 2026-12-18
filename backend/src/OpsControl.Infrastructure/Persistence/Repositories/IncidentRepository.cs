using Microsoft.EntityFrameworkCore;
using OpsControl.Application.Incidents;
using OpsControl.Domain.Incidents;

namespace OpsControl.Infrastructure.Persistence.Repositories;

internal sealed class IncidentRepository(OpsControlDbContext db) : IIncidentRepository
{
    private static readonly string[] ReconciliationRules = ["C2", "C3", "C4"];

    public Task<Incident?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Incidents.Include(i => i.Events).FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Incident>> ListAsync(IncidentStatus? status, string? assignedTo, CancellationToken cancellationToken) =>
        await db.Incidents.AsNoTracking()
            .Where(i => status == null || i.Status == status)
            .Where(i => assignedTo == null || i.AssignedTo == assignedTo)
            // La prioridad se guarda como texto: ordenarla tal cual daría High, Low, Medium
            .OrderBy(i => i.Priority == IncidentPriority.High ? 0 : i.Priority == IncidentPriority.Medium ? 1 : 2)
            // Las de un mismo lote comparten instante: sin el pedido, su orden sería el azar del Guid
            .ThenBy(i => i.CreatedAt).ThenBy(i => i.Reference).ThenBy(i => i.Id)
            .Take(100) // la paginación de verdad llega con la bandeja, en el módulo 07
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<(string RuleCode, string Reference)>> ListActiveAsync(
        IReadOnlyCollection<string> references, CancellationToken cancellationToken)
    {
        var active = await db.Incidents.AsNoTracking()
            .Where(i => i.Status == IncidentStatus.Open || i.Status == IncidentStatus.InReview)
            .Where(i => ReconciliationRules.Contains(i.RuleCode) && references.Contains(i.Reference))
            .Select(i => new { i.RuleCode, i.Reference })
            .ToListAsync(cancellationToken);
        return active.Select(i => (i.RuleCode, i.Reference)).ToHashSet();
    }

    public void AddRange(IEnumerable<Incident> incidents) => db.Incidents.AddRange(incidents);
}
