using Microsoft.Extensions.Logging;
using OpsControl.Application.Common;
using OpsControl.Application.Validation;
using OpsControl.Domain.Sources;

namespace OpsControl.Application.Sources;

/// <summary>
/// Casos de uso de las fuentes de datos (HU-08). Orquesta: busca, pide al dominio que aplique sus reglas y guarda.
/// No conoce HTTP ni EF Core; por eso se prueba con un repositorio falso en memoria.
/// </summary>
public sealed partial class DataSourceService(
    IDataSourceRepository sources,
    ValidationEngine validation,
    IUnitOfWork unitOfWork,
    ILogger<DataSourceService> logger)
{
    public async Task<IReadOnlyList<DataSourceDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await sources.ListAsync(cancellationToken);
        return [.. all.Select(DataSourceDto.From)];
    }

    public async Task<Result<DataSourceDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var source = await sources.GetByIdAsync(id, cancellationToken);
        return source is null ? DataSourceErrors.NotFound(id) : DataSourceDto.From(source);
    }

    public async Task<Result<DataSourceDto>> CreateAsync(CreateDataSourceCommand command, CancellationToken cancellationToken)
    {
        // El dominio normaliza el código; comparamos ya normalizado para que "ventas" choque con "VENTAS"
        var source = DataSource.Create(command.Code, command.Name, command.Kind);
        if (await sources.CodeExistsAsync(source.Code, cancellationToken))
            return DataSourceErrors.CodeTaken(source.Code);

        // Una fuente nueva valida con todas las reglas; el administrador desactiva las que no apliquen (HU-08)
        foreach (var rule in validation.Rules)
            source.AddRule(rule.Code, rule.Description);

        sources.Add(source);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            // Otra petición guardó el mismo código entre nuestra comprobación y nuestro guardado
            return DataSourceErrors.CodeTaken(source.Code);
        }

        LogCreated(source.Code, source.Id);
        return DataSourceDto.From(source);
    }

    public async Task<Result<DataSourceDto>> UpdateAsync(Guid id, UpdateDataSourceCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.GetByIdAsync(id, cancellationToken);
        if (source is null)
            return DataSourceErrors.NotFound(id);

        source.Rename(command.Name);
        if (command.IsActive) source.Activate(); else source.Deactivate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return DataSourceDto.From(source);
    }

    // Logs estructurados: SourceCode y SourceId se guardan como campos, no como texto pegado; se pueden filtrar
    [LoggerMessage(Level = LogLevel.Information, Message = "Fuente {SourceCode} creada con id {SourceId}")]
    private partial void LogCreated(string sourceCode, Guid sourceId);
}
