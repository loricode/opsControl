using Microsoft.Extensions.Logging;
using OpsControl.Application.Common;
using OpsControl.Domain.Common;
using OpsControl.Domain.Incidents;

namespace OpsControl.Application.Incidents;

/// <summary>
/// HU-04 y HU-05: asignar, revisar y cerrar incidencias. Las cuatro acciones son la misma secuencia
/// —cargar, pedirle el cambio al dominio, guardar—; qué está permitido lo decide <see cref="Incident"/>.
/// </summary>
public sealed partial class IncidentService(
    IIncidentRepository incidents, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<IncidentService> logger)
{
    public async Task<PageDto<IncidentDto>> SearchAsync(IncidentSearch search, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(search);
        var (items, total) = await incidents.SearchAsync(search, cancellationToken);
        return new PageDto<IncidentDto>([.. items.Select(IncidentDto.From)], total, search.Page, search.PageSize);
    }

    public async Task<Result<IncidentDetailDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var incident = await incidents.GetByIdAsync(id, cancellationToken);
        return incident is null ? NotFound(id) : IncidentDetailDto.From(incident);
    }

    public Task<Result<IncidentDetailDto>> AssignAsync(Guid id, string analyst, Actor by, CancellationToken cancellationToken) =>
        ChangeAsync(id, by, (incident, at) => incident.AssignTo(analyst, by, at), cancellationToken);

    public Task<Result<IncidentDetailDto>> StartReviewAsync(Guid id, string? comment, Actor by, CancellationToken cancellationToken) =>
        ChangeAsync(id, by, (incident, at) => incident.StartReview(by, comment, at), cancellationToken);

    public Task<Result<IncidentDetailDto>> ResolveAsync(Guid id, string comment, Actor by, CancellationToken cancellationToken) =>
        ChangeAsync(id, by, (incident, at) => incident.Resolve(by, comment, at), cancellationToken);

    public Task<Result<IncidentDetailDto>> DiscardAsync(Guid id, string comment, Actor by, CancellationToken cancellationToken) =>
        ChangeAsync(id, by, (incident, at) => incident.Discard(by, comment, at), cancellationToken);

    private async Task<Result<IncidentDetailDto>> ChangeAsync(
        Guid id, Actor by, Action<Incident, DateTimeOffset> change, CancellationToken cancellationToken)
    {
        var incident = await incidents.GetByIdAsync(id, cancellationToken);
        if (incident is null)
            return NotFound(id);

        change(incident, clock.GetUtcNow()); // si la regla no lo permite, lanza y no se guarda nada
        await unitOfWork.SaveChangesAsync(cancellationToken);

        LogChanged(incident.Id, incident.Status, by.Name);
        return IncidentDetailDto.From(incident);
    }

    private static AppError NotFound(Guid id) => AppError.NotFound("incidents.not_found", $"No existe la incidencia {id}.");

    [LoggerMessage(Level = LogLevel.Information, Message = "Incidencia {IncidentId}: {Status}, por {Actor}")]
    private partial void LogChanged(Guid incidentId, IncidentStatus status, string actor);
}
