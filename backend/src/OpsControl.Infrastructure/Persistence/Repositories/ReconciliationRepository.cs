using Microsoft.EntityFrameworkCore;
using OpsControl.Application.Reconciliation;
using OpsControl.Domain.Reconciliation;

namespace OpsControl.Infrastructure.Persistence.Repositories;

internal sealed class ReconciliationRepository(OpsControlDbContext db) : IReconciliationRepository
{
    public Task<ReconciliationRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.ReconciliationRuns.AsNoTracking().Include(r => r.Discrepancies).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public void Add(ReconciliationRun run) => db.ReconciliationRuns.Add(run);
}
