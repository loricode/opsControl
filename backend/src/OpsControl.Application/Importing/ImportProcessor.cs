using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OpsControl.Application.Common;
using OpsControl.Application.Incidents;
using OpsControl.Application.Sources;
using OpsControl.Application.Validation;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Incidents;

namespace OpsControl.Application.Importing;

/// <summary>
/// HU-01 y HU-02, la parte lenta: leer el archivo de un lote, comprobar sus columnas, validar sus filas
/// con las reglas activas de la fuente y guardarlo todo. Lo llama el servicio en segundo plano, nunca una petición HTTP.
/// </summary>
public sealed partial class ImportProcessor(
    IImportBatchRepository batches,
    IDataSourceRepository sources,
    IFileStore files,
    IEnumerable<IFileReader> readers,
    ValidationEngine validation,
    IIncidentRepository incidents,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<ImportProcessor> logger)
{
    public async Task ProcessAsync(Guid batchId, CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdAsync(batchId, cancellationToken);
        // La cola puede traer un lote dos veces (al arrancar se reencolan los Pendientes): procesar es idempotente
        if (batch is null || batch.Status != BatchStatus.Pending)
            return;

        var source = await sources.GetByIdAsync(batch.DataSourceId, cancellationToken)
            ?? throw new InvalidOperationException($"El lote {batch.Id} apunta a una fuente que no existe.");
        var layout = SourceLayout.For(source.Kind);
        var storedName = ImportService.StoredName(batch);

        // Medir antes de optimizar: cuánto se va en leer, en validar y en guardar
        var started = Stopwatch.GetTimestamp();
        var table = ReadFile(batch, storedName, out var unreadableReason);
        var read = Stopwatch.GetElapsedTime(started);
        var validated = read;
        var rejection = RejectionReason(table, layout, unreadableReason);

        if (rejection is not null)
        {
            batch.Reject(rejection);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else
        {
            List<ImportRecord> records = [.. table!.Rows.Select(row =>
                ImportRecord.Create(batch.Id, row.Number, row.Values.GetValueOrDefault(layout.KeyColumn, string.Empty), layout.Pick(row.Values)))];

            // R5 compara con el día en que se subió el archivo, no con el día en que se procesa (puede ser después de un reinicio)
            var context = new ValidationContext(layout, DateOnly.FromDateTime(batch.CreatedAt.UtcDateTime));
            var enabled = source.Rules.Where(rule => rule.IsEnabled).Select(rule => rule.Code).ToHashSet();
            var issues = validation.Validate(records, context, enabled);
            validated = Stopwatch.GetElapsedTime(started);

            batch.MarkProcessed(records.Count, records.Count(record => record.HasErrors));
            // HU-04: cada error, una incidencia. Se agregan aquí y las guarda la misma transacción del lote
            var orders = records.ToDictionary(record => record.Id, record => record.Key);
            var now = clock.GetUtcNow();
            incidents.AddRange(issues.Select(issue => IncidentFactory.FromIssue(issue, orders[issue.ImportRecordId], now)));

            // Filas, errores, incidencias y estado en una sola transacción: nunca un lote Procesado con la mitad de sus filas
            await batches.SaveProcessedAsync(batch, records, issues, cancellationToken);
        }

        files.Delete(storedName);
        var total = Stopwatch.GetElapsedTime(started);

        LogFinished(batch.FileName, batch.Status, batch.TotalRows, batch.InvalidRows, batch.RejectionReason ?? string.Empty);
        LogTimings(batch.FileName, (long)read.TotalMilliseconds, (long)(validated - read).TotalMilliseconds, (long)(total - validated).TotalMilliseconds);
    }

    /// <summary>Para el último recurso: un error inesperado no puede dejar el lote Pendiente para siempre.</summary>
    public async Task RejectAsync(Guid batchId, string reason, CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdAsync(batchId, cancellationToken);
        if (batch is null || batch.Status != BatchStatus.Pending)
            return;

        batch.Reject(reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string? RejectionReason(FileTable? table, SourceLayout layout, string? unreadableReason)
    {
        if (table is null)
            return unreadableReason;
        var missing = layout.MissingColumns(table.Headers);
        if (missing.Count > 0)
            return $"Faltan las columnas: {string.Join(", ", missing)}.";
        return table.Rows.Count == 0 ? "El archivo no tiene filas de datos." : null;
    }

    private FileTable? ReadFile(ImportBatch batch, string storedName, out string? unreadableReason)
    {
        unreadableReason = null;
        var extension = Path.GetExtension(batch.FileName).ToLowerInvariant();
        var reader = readers.First(r => r.Extensions.Contains(extension));
        try
        {
            using var content = files.OpenRead(storedName);
            return reader.Read(content);
        }
        catch (UnreadableFileException ex)
        {
            unreadableReason = $"No se pudo leer el archivo: {ex.Message}";
        }
        catch (FileNotFoundException)
        {
            unreadableReason = "El archivo ya no está disponible; vuelve a subirlo.";
        }
        return null;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Lote {FileName} terminado: {Status} con {TotalRows} filas, {InvalidRows} con error. {Reason}")]
    private partial void LogFinished(string fileName, BatchStatus status, int totalRows, int invalidRows, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Lote {FileName}: leer {ReadMs} ms · validar {ValidateMs} ms · guardar {SaveMs} ms")]
    private partial void LogTimings(string fileName, long readMs, long validateMs, long saveMs);
}
