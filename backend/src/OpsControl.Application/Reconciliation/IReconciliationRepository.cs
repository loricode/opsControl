using OpsControl.Domain.Reconciliation;

namespace OpsControl.Application.Reconciliation;

public interface IReconciliationRepository
{
    /// <summary>La ejecución con todas sus diferencias.</summary>
    Task<ReconciliationRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    void Add(ReconciliationRun run);
}
