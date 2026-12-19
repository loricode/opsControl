using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OpsControl.Application.Incidents;
using OpsControl.Domain.Incidents;

namespace OpsControl.Infrastructure.Persistence.Repositories;

internal sealed class IncidentRepository(OpsControlDbContext db) : IIncidentRepository
{
    private static readonly string[] ReconciliationRules = ["C2", "C3", "C4"];

    // La prioridad se guarda como texto: ordenarla tal cual daría High, Low, Medium. Una expresión, no un método,
    // para que EF la traduzca a un CASE en SQL en vez de intentar ejecutarla en memoria
    private static readonly Expression<Func<Incident, int>> PriorityRank =
        i => i.Priority == IncidentPriority.High ? 0 : i.Priority == IncidentPriority.Medium ? 1 : 2;

    public Task<Incident?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Incidents.Include(i => i.Events).FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Incident> Items, int Total)> SearchAsync(IncidentSearch search, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(search);

        // IQueryable: cada Where se suma a la consulta, y nada viaja a la base hasta CountAsync o ToListAsync.
        // Solo se agrega el filtro que llegó: un WHERE sin condiciones inútiles es más fácil de leer y de optimizar
        var query = db.Incidents.AsNoTracking();
        if (search.Status is { } status)
            query = query.Where(i => i.Status == status);
        if (search.Priority is { } priority)
            query = query.Where(i => i.Priority == priority);
        // Los valores se calculan antes, fuera de la expresión: así llegan a SQL como parámetros, no como funciones
        if (!string.IsNullOrWhiteSpace(search.RuleCode))
        {
            var rule = search.RuleCode.Trim().ToUpperInvariant();
            query = query.Where(i => i.RuleCode == rule);
        }
        if (!string.IsNullOrWhiteSpace(search.AssignedTo))
        {
            var assignee = search.AssignedTo.Trim();
            query = query.Where(i => i.AssignedTo == assignee);
        }
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            // ILIKE '%texto%' no puede usar un índice B-tree; el índice GIN de trigramas (ver IncidentConfiguration) sí
            var pattern = $"%{EscapeLike(search.Text.Trim())}%";
            query = query.Where(i => EF.Functions.ILike(i.Title, pattern, @"\"));
        }

        // Dos viajes: el total (para saber cuántas páginas hay) y la página. Los dos con los mismos filtros
        var total = await query.CountAsync(cancellationToken);
        var items = await Order(query, search.Sort, search.Descending)
            .Skip(search.Skip).Take(search.PageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    // El orden principal lo elige quien pide; los desempates son siempre los mismos, y el último es único (el Id).
    // Sin un orden total, dos filas empatadas pueden cambiar de sitio entre una página y la siguiente
    private static IQueryable<Incident> Order(IQueryable<Incident> query, IncidentSort sort, bool descending)
    {
        var ordered = sort switch
        {
            IncidentSort.Priority => descending ? query.OrderByDescending(PriorityRank) : query.OrderBy(PriorityRank),
            IncidentSort.CreatedAt => descending ? query.OrderByDescending(i => i.CreatedAt) : query.OrderBy(i => i.CreatedAt),
            IncidentSort.Reference => descending ? query.OrderByDescending(i => i.Reference) : query.OrderBy(i => i.Reference),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Orden desconocido."),
        };
        // Las de un mismo lote comparten instante: sin el pedido, su orden sería el azar del Guid
        return ordered.ThenBy(i => i.CreatedAt).ThenBy(i => i.Reference).ThenBy(i => i.Id);
    }

    // Quien busca "100%" busca ese texto, no "100 seguido de cualquier cosa"
    private static string EscapeLike(string text) =>
        text.Replace(@"\", @"\\", StringComparison.Ordinal).Replace("%", @"\%", StringComparison.Ordinal).Replace("_", @"\_", StringComparison.Ordinal);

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
