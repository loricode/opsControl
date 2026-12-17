using Microsoft.EntityFrameworkCore;
using OpsControl.Domain.Common;

namespace OpsControl.Infrastructure.Persistence;

public sealed class OpsControlDbContext(DbContextOptions<OpsControlDbContext> options, TimeProvider clock)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Cada entidad tiene su propia clase IEntityTypeConfiguration en Persistence/Configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OpsControlDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
