using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsControl.Domain.Sources;

namespace OpsControl.Infrastructure.Persistence.Configurations;

internal sealed class DataSourceConfiguration : IEntityTypeConfiguration<DataSource>
{
    public void Configure(EntityTypeBuilder<DataSource> builder)
    {
        builder.Property(s => s.Code).HasMaxLength(32);
        builder.Property(s => s.Name).HasMaxLength(120);
        builder.HasIndex(s => s.Code).IsUnique();

        // La colección pública es de solo lectura: EF escribe en el campo privado _rules
        builder.HasMany(s => s.Rules).WithOne().HasForeignKey(r => r.DataSourceId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Rules).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ValidationRuleConfiguration : IEntityTypeConfiguration<ValidationRule>
{
    public void Configure(EntityTypeBuilder<ValidationRule> builder)
    {
        builder.Property(r => r.Code).HasMaxLength(16);
        builder.Property(r => r.Description).HasMaxLength(300);

        // La base de datos también garantiza "una regla por código y fuente", no solo el dominio
        builder.HasIndex(r => new { r.DataSourceId, r.Code }).IsUnique();
    }
}
