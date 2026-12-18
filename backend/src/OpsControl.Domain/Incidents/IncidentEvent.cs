using OpsControl.Domain.Common;

namespace OpsControl.Domain.Incidents;

/// <summary>
/// Una línea del historial de una incidencia: quién, cuándo, qué cambió y por qué (HU-05).
/// Solo se agregan; nunca se modifican ni se borran.
/// </summary>
public sealed class IncidentEvent : Entity
{
    private IncidentEvent() { }

    public Guid IncidentId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public IncidentStatus Status { get; private set; }
    public string ActorName { get; private set; } = string.Empty;
    public string? Comment { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    internal static IncidentEvent Create(Guid incidentId, string description, IncidentStatus status, Actor actor, string? comment, DateTimeOffset occurredAt) =>
        new()
        {
            IncidentId = incidentId,
            Description = description,
            Status = status,
            ActorName = actor.Name,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            OccurredAt = occurredAt,
        };
}
