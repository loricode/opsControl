using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsControl.Domain.Incidents;

namespace OpsControl.Infrastructure.Persistence.Configurations;

internal sealed class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.Property(i => i.Title).HasMaxLength(200);
        builder.Property(i => i.RuleCode).HasMaxLength(16);
        builder.Property(i => i.AssignedTo).HasMaxLength(120);
        builder.Property(i => i.Reference).HasMaxLength(64);
        builder.Ignore(i => i.IsClosed);

        // Concurrencia optimista: xmin es una columna del sistema que PostgreSQL cambia sola en cada UPDATE.
        // Si alguien guardó entre nuestra lectura y nuestro UPDATE, EF no encuentra la fila y avisa
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();

        builder.HasMany(i => i.Events).WithOne().HasForeignKey(e => e.IncidentId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Events).UsePropertyAccessMode(PropertyAccessMode.Field);

        // La bandeja filtra por estado y por responsable
        builder.HasIndex(i => new { i.Status, i.AssignedTo });
        builder.HasIndex(i => i.SourceId);

        // La búsqueda de la bandeja es ILIKE '%texto%': un B-tree no sirve si el texto no está al principio.
        // Un índice GIN de trigramas parte el título en trozos de tres letras y encuentra el texto en cualquier posición
        builder.HasIndex(i => i.Title).HasMethod("gin").HasOperators("gin_trgm_ops");

        // Una sola incidencia activa por diferencia (regla + pedido), aunque dos personas concilien a la vez.
        // Índice parcial: las ya cerradas no cuentan, porque el mismo problema puede volver otro mes
        builder.HasIndex(i => new { i.RuleCode, i.Reference }).IsUnique()
            .HasFilter("status IN ('Open', 'InReview') AND rule_code IN ('C2', 'C3', 'C4')");
    }
}

internal sealed class IncidentEventConfiguration : IEntityTypeConfiguration<IncidentEvent>
{
    public void Configure(EntityTypeBuilder<IncidentEvent> builder)
    {
        builder.Property(e => e.Description).HasMaxLength(200);
        builder.Property(e => e.ActorName).HasMaxLength(120);
        builder.Property(e => e.Comment).HasMaxLength(2000);
        builder.HasIndex(e => new { e.IncidentId, e.OccurredAt });
    }
}
