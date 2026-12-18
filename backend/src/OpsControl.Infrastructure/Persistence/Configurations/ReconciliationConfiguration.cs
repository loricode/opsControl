using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Reconciliation;

namespace OpsControl.Infrastructure.Persistence.Configurations;

internal sealed class ReconciliationRunConfiguration : IEntityTypeConfiguration<ReconciliationRun>
{
    public void Configure(EntityTypeBuilder<ReconciliationRun> builder)
    {
        // Dinero: numeric con precisión fija, nunca double
        builder.Property(r => r.Tolerance).HasPrecision(18, 2);

        // Dos claves foráneas a la misma tabla: hay que nombrar cada relación
        builder.HasOne<ImportBatch>().WithMany().HasForeignKey(r => r.SalesBatchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ImportBatch>().WithMany().HasForeignKey(r => r.BillingBatchId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(r => r.Discrepancies).WithOne().HasForeignKey(d => d.ReconciliationRunId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Discrepancies).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class DiscrepancyConfiguration : IEntityTypeConfiguration<Discrepancy>
{
    public void Configure(EntityTypeBuilder<Discrepancy> builder)
    {
        builder.Property(d => d.Key).HasMaxLength(64);
        builder.Property(d => d.SalesAmount).HasPrecision(18, 2);
        builder.Property(d => d.BillingAmount).HasPrecision(18, 2);
    }
}
