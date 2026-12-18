namespace OpsControl.Application.Common;

/// <summary>Confirma en un solo paso todos los cambios del caso de uso. La implementa el DbContext en Infrastructure.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
