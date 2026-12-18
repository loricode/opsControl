using OpsControl.Domain.Importing;

namespace OpsControl.Application.Importing;

public sealed record ImportBatchDto(
    Guid Id,
    Guid DataSourceId,
    string FileName,
    BatchStatus Status,
    int TotalRows,
    int ValidRows,
    int InvalidRows,
    string? RejectionReason,
    string UploadedBy,
    DateTimeOffset CreatedAt)
{
    public static ImportBatchDto From(ImportBatch batch) => new(
        batch.Id, batch.DataSourceId, batch.FileName, batch.Status, batch.TotalRows, batch.ValidRows,
        batch.InvalidRows, batch.RejectionReason, batch.UploadedBy, batch.CreatedAt);
}

/// <summary>HU-02: cada error con su fila, columna, valor recibido y la regla que falló.</summary>
public sealed record ValidationIssueDto(int RowNumber, string RuleCode, string Column, string? Value, string Message)
{
    public static ValidationIssueDto From(ValidationIssue issue) =>
        new(issue.RowNumber, issue.RuleCode, issue.Column, issue.Value, issue.Message);
}

/// <summary>El resumen por regla siempre está completo; la lista se corta en <see cref="ImportLimits.MaxIssuesListed"/>.</summary>
public sealed record ImportIssuesDto(Guid BatchId, int Total, IReadOnlyDictionary<string, int> ByRule, IReadOnlyList<ValidationIssueDto> Items);

/// <summary>El archivo como lo entrega HTTP, pero sin IFormFile: Application no conoce ASP.NET Core.</summary>
public sealed record UploadFileCommand(Guid DataSourceId, string FileName, long Length, Stream Content);

public static class ImportLimits
{
    // HU-01: "más de 20 MB se rechaza antes de crear el lote"
    public const long MaxFileBytes = 20 * 1024 * 1024;

    // Un lote con 10 000 errores no se manda entero en una respuesta; la paginación llega con la bandeja (módulo 07)
    public const int MaxIssuesListed = 500;
}
