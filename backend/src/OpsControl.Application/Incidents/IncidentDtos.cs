using OpsControl.Domain.Incidents;

namespace OpsControl.Application.Incidents;

/// <summary>Lo que muestra la bandeja: sin historial, que solo se pide al abrir una.</summary>
public sealed record IncidentDto(
    Guid Id, string Title, string RuleCode, string Reference, IncidentPriority Priority,
    IncidentStatus Status, string? AssignedTo, DateTimeOffset CreatedAt)
{
    public static IncidentDto From(Incident incident)
    {
        ArgumentNullException.ThrowIfNull(incident);
        return new(incident.Id, incident.Title, incident.RuleCode, incident.Reference, incident.Priority,
            incident.Status, incident.AssignedTo, incident.CreatedAt);
    }
}

public sealed record IncidentEventDto(DateTimeOffset OccurredAt, string Description, string ActorName, string? Comment)
{
    public static IncidentEventDto From(IncidentEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return new(e.OccurredAt, e.Description, e.ActorName, e.Comment);
    }
}

/// <param name="SourceId">El error de validación o la diferencia que la originó.</param>
public sealed record IncidentDetailDto(IncidentDto Incident, Guid SourceId, IReadOnlyList<IncidentEventDto> History)
{
    public static IncidentDetailDto From(Incident incident)
    {
        ArgumentNullException.ThrowIfNull(incident);
        // La base no garantiza ningún orden al traer los eventos: el historial se ordena siempre aquí
        return new(IncidentDto.From(incident), incident.SourceId,
            [.. incident.Events.OrderBy(e => e.OccurredAt).ThenBy(e => e.Id).Select(IncidentEventDto.From)]);
    }
}
