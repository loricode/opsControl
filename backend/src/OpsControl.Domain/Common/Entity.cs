namespace OpsControl.Domain.Common;

/// <summary>
/// Clase base para todas las entidades del dominio.
/// Usamos Guid v7: ordenable por tiempo, ideal como clave primaria en bases de datos.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
