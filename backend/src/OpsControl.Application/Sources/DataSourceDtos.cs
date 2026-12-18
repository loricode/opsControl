using OpsControl.Domain.Sources;

namespace OpsControl.Application.Sources;

/// <summary>Lo que se devuelve hacia fuera. Nunca la entidad: así el contrato de la API no cambia si cambia el dominio.</summary>
public sealed record DataSourceDto(Guid Id, string Code, string Name, SourceKind Kind, bool IsActive, DateTimeOffset CreatedAt)
{
    public static DataSourceDto From(DataSource source) =>
        new(source.Id, source.Code, source.Name, source.Kind, source.IsActive, source.CreatedAt);
}

public sealed record CreateDataSourceCommand(string Code, string Name, SourceKind Kind);

public sealed record UpdateDataSourceCommand(string Name, bool IsActive);
