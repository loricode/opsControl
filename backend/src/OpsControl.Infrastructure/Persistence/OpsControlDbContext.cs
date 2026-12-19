using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpsControl.Application.Common;
using OpsControl.Domain.Common;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Incidents;
using OpsControl.Domain.Reconciliation;
using OpsControl.Domain.Sources;

namespace OpsControl.Infrastructure.Persistence;

public sealed class OpsControlDbContext(DbContextOptions<OpsControlDbContext> options, TimeProvider clock)
    : DbContext(options), IUnitOfWork
{
    // Un DbSet por raíz o por entidad que se consulta sola; los nombres en plural dan nombre a las tablas
    public DbSet<DataSource> DataSources => Set<DataSource>();
    public DbSet<ValidationRule> ValidationRules => Set<ValidationRule>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportRecord> ImportRecords => Set<ImportRecord>();
    public DbSet<ValidationIssue> ValidationIssues => Set<ValidationIssue>();
    public DbSet<ReconciliationRun> ReconciliationRuns => Set<ReconciliationRun>();
    public DbSet<Discrepancy> Discrepancies => Set<Discrepancy>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentEvent> IncidentEvents => Set<IncidentEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Todos los enums se guardan como texto: "Pending" se entiende en un SELECT; un 0 no
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // pg_trgm (trigramas) para buscar dentro del texto. database/init ya la crea en Docker, pero la migración
        // no puede depender de eso: una base nueva, como la de las pruebas, también la necesita
        modelBuilder.HasPostgresExtension("pg_trgm");

        // Cada entidad tiene su propia clase IEntityTypeConfiguration en Persistence/Configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OpsControlDbContext).Assembly);

        // El dominio genera los Id (Guid v7). Si EF creyera que los genera él, un evento nuevo agregado
        // a una incidencia ya guardada parecería "existente" y EF intentaría un UPDATE en vez de un INSERT.
        foreach (var entity in modelBuilder.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
            modelBuilder.Entity(entity.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }

        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // El UPDATE con la versión leída no encontró la fila: otra petición la cambió antes
            throw new ConcurrencyConflictException("Otra petición cambió el registro primero.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            // 23505: el índice único rechazó un duplicado. Se traduce a algo que Application entiende sin conocer Npgsql
            throw new DuplicateKeyException($"Valor repetido en {pg.ConstraintName}.", ex);
        }
    }
}
