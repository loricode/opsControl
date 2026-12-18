using Microsoft.EntityFrameworkCore;
using OpsControl.Application.Sources;
using OpsControl.Domain.Sources;

namespace OpsControl.Infrastructure.Persistence.Repositories;

/// <summary>El contrato de Application, cumplido con EF Core. Las consultas viven aquí, no en los endpoints.</summary>
internal sealed class DataSourceRepository(OpsControlDbContext db) : IDataSourceRepository
{
    public async Task<IReadOnlyList<DataSource>> ListAsync(CancellationToken cancellationToken) =>
        // AsNoTracking: es solo lectura, EF no necesita vigilar cambios
        await db.DataSources.AsNoTracking().OrderBy(s => s.Code).ToListAsync(cancellationToken);

    public Task<DataSource?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        // Con sus reglas: el procesador necesita saber cuáles están activas
        db.DataSources.Include(s => s.Rules).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken) =>
        db.DataSources.AnyAsync(s => s.Code == code, cancellationToken);

    public void Add(DataSource source) => db.DataSources.Add(source);
}
