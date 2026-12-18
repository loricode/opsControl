using OpsControl.Domain.Sources;

namespace OpsControl.Application.Sources;

/// <summary>
/// Lo que la aplicación necesita de la persistencia para las fuentes, y nada más.
/// Application define el contrato; Infrastructure lo cumple con EF Core (la dependencia apunta hacia dentro).
/// </summary>
public interface IDataSourceRepository
{
    Task<IReadOnlyList<DataSource>> ListAsync(CancellationToken cancellationToken);

    Task<DataSource?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken);

    void Add(DataSource source);
}
