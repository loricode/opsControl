using Microsoft.Extensions.Logging;
using OpsControl.Application.Common;
using OpsControl.Application.Importing;
using OpsControl.Application.Incidents;
using OpsControl.Application.Sources;
using OpsControl.Application.Validation;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Incidents;
using OpsControl.Domain.Reconciliation;
using OpsControl.Domain.Sources;

namespace OpsControl.Application.Reconciliation;

/// <summary>
/// HU-03: conciliar un lote de ventas con uno de facturación. Aquí se comprueba que los lotes sirvan,
/// se leen y se guarda; las reglas C1–C5 son del dominio (<see cref="ReconciliationRun.Compare"/>).
/// </summary>
public sealed partial class ReconciliationService(
    IImportBatchRepository batches,
    IDataSourceRepository sources,
    IReconciliationRepository reconciliations,
    IIncidentRepository incidents,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<ReconciliationService> logger)
{
    public async Task<Result<ReconciliationDto>> RunAsync(Guid salesBatchId, Guid billingBatchId, CancellationToken cancellationToken)
    {
        var error = await CheckBatchAsync(salesBatchId, SourceKind.Sales, cancellationToken)
            ?? await CheckBatchAsync(billingBatchId, SourceKind.Billing, cancellationToken);
        if (error is not null)
            return error;

        var run = ReconciliationRun.Start(salesBatchId, billingBatchId);
        run.Compare(
            await ReadAsync(salesBatchId, SourceLayout.Sales, cancellationToken),
            await ReadAsync(billingBatchId, SourceLayout.Billing, cancellationToken));

        reconciliations.Add(run);
        var opened = await OpenIncidentsAsync(run, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        LogReconciled(run.Id, run.MatchedOrders, run.ExcludedOrders, run.Discrepancies.Count, opened);
        return ReconciliationDto.From(run);
    }

    public async Task<Result<ReconciliationDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var run = await reconciliations.GetByIdAsync(id, cancellationToken);
        return run is null ? ReconciliationErrors.NotFound(id) : ReconciliationDto.From(run);
    }

    /// <summary>
    /// Una incidencia por diferencia, salvo las que ya tienen una activa: conciliar otra vez, o con un archivo
    /// corregido a medias, no puede llenar la bandeja de copias del mismo problema.
    /// </summary>
    private async Task<int> OpenIncidentsAsync(ReconciliationRun run, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var candidates = run.Discrepancies.Select(d => IncidentFactory.FromDiscrepancy(d, now)).ToList();
        var active = await incidents.ListActiveAsync([.. candidates.Select(i => i.Reference)], cancellationToken);
        var fresh = candidates.Where(i => !active.Contains((i.RuleCode, i.Reference))).ToList();

        incidents.AddRange(fresh);
        return fresh.Count;
    }

    /// <summary>Null si el lote sirve. Que los dos sean de tipos distintos ya impide conciliar un lote consigo mismo.</summary>
    private async Task<AppError?> CheckBatchAsync(Guid batchId, SourceKind expected, CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdAsync(batchId, cancellationToken);
        if (batch is null)
            return ImportErrors.NotFound(batchId);

        var source = await sources.GetByIdAsync(batch.DataSourceId, cancellationToken);
        if (source?.Kind != expected)
            return ReconciliationErrors.WrongSource(batch.FileName, expected);

        return batch.Status == BatchStatus.Processed ? null : ReconciliationErrors.BatchNotProcessed(batch.FileName);
    }

    private async Task<IReadOnlyList<ReconciliationEntry>> ReadAsync(Guid batchId, SourceLayout layout, CancellationToken cancellationToken)
    {
        var records = await batches.ListRecordsAsync(batchId, cancellationToken);
        // El valor se lee igual que en R3: si cada quien lo leyera a su manera, una fila válida podría cambiar de monto
        return [.. records.Select(r => new ReconciliationEntry(
            r.Key,
            RuleValues.TryAmount(r.Values.GetValueOrDefault(layout.AmountColumn, string.Empty), out var amount) ? amount : null,
            r.HasErrors))];
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Conciliación {RunId}: {Matched} pedidos coinciden, {Excluded} excluidos, {Discrepancies} diferencias, {Incidents} incidencias nuevas")]
    private partial void LogReconciled(Guid runId, int matched, int excluded, int discrepancies, int incidents);
}
