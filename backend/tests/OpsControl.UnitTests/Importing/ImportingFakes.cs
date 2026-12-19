using System.Text;
using OpsControl.Application.Common;
using OpsControl.Application.Importing;
using OpsControl.Application.Incidents;
using OpsControl.Application.Sources;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Incidents;
using OpsControl.Domain.Sources;

namespace OpsControl.UnitTests.Importing;

// Dobles en memoria para los casos de uso de importación: sin base, sin disco, sin cola real

internal sealed class InMemorySources : IDataSourceRepository
{
    public List<DataSource> Items { get; } = [];

    public Task<IReadOnlyList<DataSource>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<DataSource>>(Items);

    public Task<DataSource?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Items.Find(s => s.Id == id));

    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken) => Task.FromResult(Items.Exists(s => s.Code == code));

    public void Add(DataSource source) => Items.Add(source);
}

internal sealed class InMemoryBatches : IImportBatchRepository
{
    public List<ImportBatch> Items { get; } = [];
    public List<ImportRecord> Records { get; } = [];
    public List<ValidationIssue> Issues { get; } = [];

    public Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Items.Find(b => b.Id == id));

    public Task<IReadOnlyList<ImportBatch>> ListAsync(Guid? dataSourceId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportBatch>>([.. Items.Where(b => dataSourceId is null || b.DataSourceId == dataSourceId)]);

    public Task<IReadOnlyList<Guid>> ListPendingIdsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>([.. Items.Where(b => b.Status == BatchStatus.Pending).Select(b => b.Id)]);

    public void Add(ImportBatch batch) => Items.Add(batch);

    /// <summary>Cuántas veces se guardó un lote procesado: debe ser una, con todas sus filas.</summary>
    public int ProcessedSaves { get; private set; }

    public Task SaveProcessedAsync(ImportBatch batch, IReadOnlyList<ImportRecord> records, IReadOnlyList<ValidationIssue> issues, CancellationToken cancellationToken)
    {
        Records.AddRange(records);
        Issues.AddRange(issues);
        ProcessedSaves++;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ImportRecord>> ListRecordsAsync(Guid batchId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportRecord>>([.. Records.Where(r => r.ImportBatchId == batchId)]);

    public Task<IReadOnlyList<ValidationIssue>> ListIssuesAsync(Guid batchId, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ValidationIssue>>([.. Issues.Where(i => i.ImportBatchId == batchId).OrderBy(i => i.RowNumber).Take(take)]);

    public Task<IReadOnlyDictionary<string, int>> CountIssuesByRuleAsync(Guid batchId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, int>>(Issues.Where(i => i.ImportBatchId == batchId)
            .GroupBy(i => i.RuleCode).ToDictionary(g => g.Key, g => g.Count()));
}

internal sealed class InMemoryFileStore : IFileStore
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public async Task SaveAsync(string name, Stream content, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        Files[name] = copy.ToArray();
    }

    public Stream OpenRead(string name) =>
        Files.TryGetValue(name, out var bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(name);

    public void Delete(string name) => Files.Remove(name);

    public void Put(string name, string text) => Files[name] = Encoding.UTF8.GetBytes(text);
}

internal sealed class RecordingScheduler : IImportScheduler
{
    public List<Guid> Scheduled { get; } = [];

    public ValueTask ScheduleAsync(Guid batchId, CancellationToken cancellationToken)
    {
        Scheduled.Add(batchId);
        return ValueTask.CompletedTask;
    }
}

internal sealed class InMemoryIncidents : IIncidentRepository
{
    public List<Incident> Items { get; } = [];

    public Task<Incident?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Items.Find(i => i.Id == id));

    // Solo lo que las pruebas unitarias necesitan; la búsqueda de verdad es SQL y se prueba contra PostgreSQL
    public Task<(IReadOnlyList<Incident> Items, int Total)> SearchAsync(IncidentSearch search, CancellationToken cancellationToken)
    {
        var all = Items.Where(i => search.Status is null || i.Status == search.Status).ToList();
        return Task.FromResult<(IReadOnlyList<Incident>, int)>(([.. all.Skip(search.Skip).Take(search.PageSize)], all.Count));
    }

    public Task<IReadOnlySet<(string RuleCode, string Reference)>> ListActiveAsync(IReadOnlyCollection<string> references, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<(string, string)>>(Items.Where(i => !i.IsClosed && references.Contains(i.Reference))
            .Select(i => (i.RuleCode, i.Reference)).ToHashSet());

    public void AddRange(IEnumerable<Incident> incidents) => Items.AddRange(incidents);
}

internal sealed class CountingUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}
