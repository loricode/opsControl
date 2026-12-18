using OpsControl.Domain.Importing;

namespace OpsControl.Application.Importing;

public interface IImportBatchRepository
{
    Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Los más recientes primero. Sin filtro, de todas las fuentes.</summary>
    Task<IReadOnlyList<ImportBatch>> ListAsync(Guid? dataSourceId, CancellationToken cancellationToken);

    /// <summary>Los lotes que quedaron a medias, por ejemplo si la API se reinició antes de procesarlos.</summary>
    Task<IReadOnlyList<Guid>> ListPendingIdsAsync(CancellationToken cancellationToken);

    void Add(ImportBatch batch);

    /// <summary>
    /// Guarda las filas y los errores de un lote ya validado y su nuevo estado, todo o nada.
    /// Es un método aparte, y no AddRange + SaveChanges, porque con miles de filas el cómo importa: ver la implementación.
    /// </summary>
    Task SaveProcessedAsync(ImportBatch batch, IReadOnlyList<ImportRecord> records, IReadOnlyList<ValidationIssue> issues, CancellationToken cancellationToken);

    /// <summary>Todas las filas del lote, con y sin errores: la conciliación necesita saber cuáles excluir.</summary>
    Task<IReadOnlyList<ImportRecord>> ListRecordsAsync(Guid batchId, CancellationToken cancellationToken);

    /// <summary>Los errores del lote ordenados por fila, como mucho <paramref name="take"/>.</summary>
    Task<IReadOnlyList<ValidationIssue>> ListIssuesAsync(Guid batchId, int take, CancellationToken cancellationToken);

    /// <summary>Cuántos errores hay de cada regla: lo cuenta la base, no se traen todos para contarlos aquí.</summary>
    Task<IReadOnlyDictionary<string, int>> CountIssuesByRuleAsync(Guid batchId, CancellationToken cancellationToken);
}
