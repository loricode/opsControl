using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Sources;

namespace OpsControl.Infrastructure.Persistence.Configurations;

internal sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.Property(b => b.FileName).HasMaxLength(260);
        builder.Property(b => b.UploadedBy).HasMaxLength(120);
        builder.Property(b => b.RejectionReason).HasMaxLength(500);

        // ValidRows se calcula en el dominio: no es una columna
        builder.Ignore(b => b.ValidRows);

        builder.HasOne<DataSource>().WithMany().HasForeignKey(b => b.DataSourceId).OnDelete(DeleteBehavior.Restrict);

        // La pantalla de lotes lista los de una fuente, del más reciente al más antiguo
        builder.HasIndex(b => new { b.DataSourceId, b.CreatedAt });
    }
}

internal sealed class ImportRecordConfiguration : IEntityTypeConfiguration<ImportRecord>
{
    public void Configure(EntityTypeBuilder<ImportRecord> builder)
    {
        builder.Property(r => r.Key).HasMaxLength(64);

        // Los valores crudos de la fila van en una columna jsonb: cada fuente trae columnas distintas
        builder.Property(r => r.Values)
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, JsonSerializerOptions.Default),
                v => JsonSerializer.Deserialize<Dictionary<string, string>>(v, JsonSerializerOptions.Default) ?? new Dictionary<string, string>(),
                new ValueComparer<IReadOnlyDictionary<string, string>>(
                    (a, b) => a!.Count == b!.Count && !a.Except(b).Any(),
                    v => v.Aggregate(0, (hash, pair) => HashCode.Combine(hash, pair.Key, pair.Value)),
                    v => new Dictionary<string, string>(v)));

        builder.HasOne<ImportBatch>().WithMany().HasForeignKey(r => r.ImportBatchId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => new { r.ImportBatchId, r.RowNumber }).IsUnique();
        // La conciliación busca por lote y número de pedido (C1)
        builder.HasIndex(r => new { r.ImportBatchId, r.Key });
    }
}

internal sealed class ValidationIssueConfiguration : IEntityTypeConfiguration<ValidationIssue>
{
    public void Configure(EntityTypeBuilder<ValidationIssue> builder)
    {
        builder.Property(i => i.RuleCode).HasMaxLength(16);
        builder.Property(i => i.Column).HasMaxLength(64);
        builder.Property(i => i.Value).HasMaxLength(500);
        builder.Property(i => i.Message).HasMaxLength(500);

        builder.HasOne<ImportBatch>().WithMany().HasForeignKey(i => i.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
        // Sin cascada doble: al borrar el lote se borran filas y errores por su propio camino
        builder.HasOne<ImportRecord>().WithMany().HasForeignKey(i => i.ImportRecordId).OnDelete(DeleteBehavior.NoAction);

        // "¿Cuántos errores R2 tuvo este lote?" es la pregunta más común
        builder.HasIndex(i => new { i.ImportBatchId, i.RuleCode });
    }
}
