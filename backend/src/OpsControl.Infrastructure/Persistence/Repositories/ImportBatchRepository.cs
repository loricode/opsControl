using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using OpsControl.Application.Importing;
using OpsControl.Domain.Importing;

namespace OpsControl.Infrastructure.Persistence.Repositories;

internal sealed class ImportBatchRepository(OpsControlDbContext db) : IImportBatchRepository
{
    public Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.ImportBatches.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ImportBatch>> ListAsync(Guid? dataSourceId, CancellationToken cancellationToken) =>
        await db.ImportBatches.AsNoTracking()
            .Where(b => dataSourceId == null || b.DataSourceId == dataSourceId)
            .OrderByDescending(b => b.CreatedAt)
            .Take(100) // la paginación de verdad llega con la bandeja, en el módulo 07
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListPendingIdsAsync(CancellationToken cancellationToken) =>
        await db.ImportBatches.Where(b => b.Status == BatchStatus.Pending)
            .OrderBy(b => b.CreatedAt).Select(b => b.Id).ToListAsync(cancellationToken);

    public void Add(ImportBatch batch) => db.ImportBatches.Add(batch);

    /// <summary>
    /// Medido con 10 000 filas: AddRange + SaveChanges tardaba ~3 s, casi todo en el seguimiento de cambios
    /// y en armar miles de INSERT. COPY es la carga masiva de PostgreSQL: las filas viajan en binario,
    /// en un solo flujo, sin que EF las vigile. La misma transacción envuelve los dos COPY y el estado del lote.
    /// </summary>
    public async Task SaveProcessedAsync(ImportBatch batch, IReadOnlyList<ImportRecord> records, IReadOnlyList<ValidationIssue> issues, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();

        // Primero las filas: cada error apunta a su fila (clave foránea)
        await using (var writer = await connection.BeginBinaryImportAsync(CopyCommand<ImportRecord>(
            nameof(ImportRecord.Id), nameof(ImportRecord.ImportBatchId), nameof(ImportRecord.RowNumber),
            nameof(ImportRecord.Key), nameof(ImportRecord.Values), nameof(ImportRecord.HasErrors)), cancellationToken))
        {
            foreach (var record in records)
            {
                await writer.StartRowAsync(cancellationToken);
                await writer.WriteAsync(record.Id, NpgsqlDbType.Uuid, cancellationToken);
                await writer.WriteAsync(record.ImportBatchId, NpgsqlDbType.Uuid, cancellationToken);
                await writer.WriteAsync(record.RowNumber, NpgsqlDbType.Integer, cancellationToken);
                await writer.WriteAsync(record.Key, NpgsqlDbType.Varchar, cancellationToken);
                // El mismo JSON que escribe la conversión de ImportRecordConfiguration: EF lo lee igual
                await writer.WriteAsync(JsonSerializer.Serialize(record.Values, JsonSerializerOptions.Default), NpgsqlDbType.Jsonb, cancellationToken);
                await writer.WriteAsync(record.HasErrors, NpgsqlDbType.Boolean, cancellationToken);
            }
            await writer.CompleteAsync(cancellationToken);
        }

        await using (var writer = await connection.BeginBinaryImportAsync(CopyCommand<ValidationIssue>(
            nameof(ValidationIssue.Id), nameof(ValidationIssue.ImportBatchId), nameof(ValidationIssue.ImportRecordId),
            nameof(ValidationIssue.RowNumber), nameof(ValidationIssue.RuleCode), nameof(ValidationIssue.Column),
            nameof(ValidationIssue.Value), nameof(ValidationIssue.Message)), cancellationToken))
        {
            foreach (var issue in issues)
            {
                await writer.StartRowAsync(cancellationToken);
                await writer.WriteAsync(issue.Id, NpgsqlDbType.Uuid, cancellationToken);
                await writer.WriteAsync(issue.ImportBatchId, NpgsqlDbType.Uuid, cancellationToken);
                await writer.WriteAsync(issue.ImportRecordId, NpgsqlDbType.Uuid, cancellationToken);
                await writer.WriteAsync(issue.RowNumber, NpgsqlDbType.Integer, cancellationToken);
                await writer.WriteAsync(issue.RuleCode, NpgsqlDbType.Varchar, cancellationToken);
                await writer.WriteAsync(issue.Column, NpgsqlDbType.Varchar, cancellationToken);
                await writer.WriteAsync(issue.Value, NpgsqlDbType.Varchar, cancellationToken); // null se escribe como NULL
                await writer.WriteAsync(issue.Message, NpgsqlDbType.Varchar, cancellationToken);
            }
            await writer.CompleteAsync(cancellationToken);
        }

        // El lote (Processed, totales) sí va por EF: es una sola fila y ya está siendo seguida
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Tabla y columnas salen del modelo de EF, no escritas a mano: si mañana cambia una convención, COPY la sigue.
    /// Entre comillas porque "values" y "column" son palabras reservadas de SQL.
    /// </summary>
    private string CopyCommand<T>(params string[] properties)
    {
        var entity = db.Model.FindEntityType(typeof(T))!;
        var columns = properties.Select(property => $"\"{entity.FindProperty(property)!.GetColumnName()}\"");
        return $"COPY \"{entity.GetTableName()}\" ({string.Join(", ", columns)}) FROM STDIN (FORMAT BINARY)";
    }

    public async Task<IReadOnlyList<ImportRecord>> ListRecordsAsync(Guid batchId, CancellationToken cancellationToken) =>
        // AsNoTracking: son solo para leer, EF no tiene que vigilar miles de filas
        await db.ImportRecords.AsNoTracking()
            .Where(r => r.ImportBatchId == batchId)
            .OrderBy(r => r.RowNumber)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ValidationIssue>> ListIssuesAsync(Guid batchId, int take, CancellationToken cancellationToken) =>
        await db.ValidationIssues.AsNoTracking()
            .Where(i => i.ImportBatchId == batchId)
            .OrderBy(i => i.RowNumber).ThenBy(i => i.RuleCode)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, int>> CountIssuesByRuleAsync(Guid batchId, CancellationToken cancellationToken) =>
        // GROUP BY en PostgreSQL: llegan cinco números, no miles de filas.
        // La proyección a { Rule, Count } es obligatoria: un GroupBy suelto EF Core no lo sabe traducir a SQL
        await db.ValidationIssues
            .Where(i => i.ImportBatchId == batchId)
            .GroupBy(i => i.RuleCode)
            .Select(g => new { Rule = g.Key, Count = g.Count() })
            .OrderBy(x => x.Rule)
            .ToDictionaryAsync(x => x.Rule, x => x.Count, cancellationToken);
}
