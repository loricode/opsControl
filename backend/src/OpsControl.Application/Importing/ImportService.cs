using Microsoft.Extensions.Logging;
using OpsControl.Application.Common;
using OpsControl.Application.Sources;
using OpsControl.Domain.Common;
using OpsControl.Domain.Importing;

namespace OpsControl.Application.Importing;

/// <summary>
/// HU-01, la parte rápida: recibir el archivo, dejarlo guardado y responder. Leerlo es trabajo de
/// <see cref="ImportProcessor"/>, en segundo plano; el analista no espera a que se procesen miles de filas.
/// </summary>
public sealed partial class ImportService(
    IDataSourceRepository sources,
    IImportBatchRepository batches,
    IFileStore files,
    IImportScheduler scheduler,
    IEnumerable<IFileReader> readers,
    IUnitOfWork unitOfWork,
    ILogger<ImportService> logger)
{
    public async Task<Result<ImportBatchDto>> UploadAsync(UploadFileCommand command, Actor uploadedBy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Primero lo que no cuesta nada: tamaño y formato, sin tocar la base
        if (command.Length == 0)
            return ImportErrors.EmptyFile();
        if (command.Length > ImportLimits.MaxFileBytes)
            return ImportErrors.FileTooLarge();

        var extension = Path.GetExtension(command.FileName).ToLowerInvariant();
        var supported = readers.SelectMany(r => r.Extensions).ToList();
        if (!supported.Contains(extension))
            return ImportErrors.UnsupportedFormat(extension, supported);

        var source = await sources.GetByIdAsync(command.DataSourceId, cancellationToken);
        if (source is null)
            return DataSourceErrors.NotFound(command.DataSourceId);
        if (!source.IsActive)
            return ImportErrors.SourceInactive(source.Code);

        var batch = ImportBatch.Create(source.Id, Path.GetFileName(command.FileName), uploadedBy);

        // El orden importa: primero el archivo, luego el lote. Si falla la base queda un archivo huérfano
        // (inofensivo); al revés, quedaría un lote Pendiente sin archivo que nadie puede procesar
        await files.SaveAsync(StoredName(batch), command.Content, cancellationToken);
        batches.Add(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Si la API se cae justo aquí, el lote ya está guardado como Pendiente: el servicio lo recoge al arrancar
        await scheduler.ScheduleAsync(batch.Id, cancellationToken);

        LogUploaded(batch.FileName, source.Code, batch.Id);
        return ImportBatchDto.From(batch);
    }

    public async Task<Result<ImportBatchDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdAsync(id, cancellationToken);
        return batch is null ? ImportErrors.NotFound(id) : ImportBatchDto.From(batch);
    }

    /// <summary>HU-02: los errores del lote. Un lote Pendiente o Rechazado simplemente no tiene errores de reglas.</summary>
    public async Task<Result<ImportIssuesDto>> GetIssuesAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await batches.GetByIdAsync(id, cancellationToken);
        if (batch is null)
            return ImportErrors.NotFound(id);

        var byRule = await batches.CountIssuesByRuleAsync(id, cancellationToken);
        var issues = await batches.ListIssuesAsync(id, ImportLimits.MaxIssuesListed, cancellationToken);
        return new ImportIssuesDto(id, byRule.Values.Sum(), byRule, [.. issues.Select(ValidationIssueDto.From)]);
    }

    public async Task<IReadOnlyList<ImportBatchDto>> ListAsync(Guid? dataSourceId, CancellationToken cancellationToken)
    {
        var all = await batches.ListAsync(dataSourceId, cancellationToken);
        return [.. all.Select(ImportBatchDto.From)];
    }

    /// <summary>El archivo se guarda con el id del lote: dos analistas pueden subir "ventas.csv" el mismo día.</summary>
    internal static string StoredName(ImportBatch batch) =>
        batch.Id + Path.GetExtension(batch.FileName).ToLowerInvariant();

    [LoggerMessage(Level = LogLevel.Information, Message = "Archivo {FileName} recibido para la fuente {SourceCode}: lote {BatchId}")]
    private partial void LogUploaded(string fileName, string sourceCode, Guid batchId);
}
