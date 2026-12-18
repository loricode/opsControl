using OpsControl.Domain.Common;

namespace OpsControl.Domain.Incidents;

/// <summary>
/// Un problema que alguien tiene que resolver: un error de validación o una diferencia de conciliación.
/// Es la raíz del agregado: el historial solo cambia a través de sus métodos, nunca desde fuera.
/// </summary>
public sealed class Incident : AuditableEntity
{
    private readonly List<IncidentEvent> _events = [];

    private Incident() { }

    public string Title { get; private set; } = string.Empty;

    /// <summary>Regla que la originó: R1–R5 o C2–C4.</summary>
    public string RuleCode { get; private set; } = string.Empty;

    /// <summary>
    /// El número de pedido, en mayúsculas (C1 no las distingue). Con la regla identifica el problema:
    /// así una diferencia que sigue ahí no abre otra incidencia cada vez que se concilia. Vacío si la fila no traía pedido.
    /// </summary>
    public string Reference { get; private set; } = string.Empty;

    public IncidentPriority Priority { get; private set; }

    /// <summary>El ValidationIssue o la Discrepancy de origen.</summary>
    public Guid SourceId { get; private set; }

    public IncidentStatus Status { get; private set; } = IncidentStatus.Open;
    public string? AssignedTo { get; private set; }
    public IReadOnlyCollection<IncidentEvent> Events => _events.AsReadOnly();

    public bool IsClosed => Status is IncidentStatus.Resolved or IncidentStatus.Discarded;

    // La hora se recibe como parámetro: el dominio no lee el reloj, así las pruebas controlan el tiempo
    public static Incident Open(string title, string ruleCode, string reference, IncidentPriority priority, Guid sourceId, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleCode);
        ArgumentNullException.ThrowIfNull(reference);

        var incident = new Incident
        {
            Title = title.Trim(),
            RuleCode = ruleCode,
            Reference = reference.Trim().ToUpperInvariant(),
            Priority = priority,
            SourceId = sourceId,
        };
        incident.Record("Abierta", Actor.SystemActor, null, at);
        return incident;
    }

    // HU-04: el supervisor asigna cada incidencia a un analista
    public void AssignTo(string analyst, Actor by, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(analyst);
        EnsureNotClosed();
        EnsureRole(by, UserRole.Supervisor, "asignar incidencias");

        AssignedTo = analyst.Trim();
        Record($"Asignada a {AssignedTo}", by, null, at);
    }

    public void StartReview(Actor by, string? comment, DateTimeOffset at) =>
        MoveTo(IncidentStatus.InReview, from: IncidentStatus.Open, by, comment, at, "En revisión");

    public void Resolve(Actor by, string comment, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(comment);
        MoveTo(IncidentStatus.Resolved, from: IncidentStatus.InReview, by, comment, at, "Resuelta");
    }

    // Solo el supervisor puede descartar: decir "esto no era un problema" es una decisión, no una tarea
    public void Discard(Actor by, string comment, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(comment);
        EnsureRole(by, UserRole.Supervisor, "descartar incidencias");
        MoveTo(IncidentStatus.Discarded, from: IncidentStatus.InReview, by, comment, at, "Descartada");
    }

    private void MoveTo(IncidentStatus to, IncidentStatus from, Actor by, string? comment, DateTimeOffset at, string description)
    {
        ArgumentNullException.ThrowIfNull(by);
        EnsureNotClosed();
        if (Status != from)
            throw new DomainException($"Una incidencia {Label(Status)} no puede pasar a {Label(to)}.");

        Status = to;
        Record(description, by, comment, at);
    }

    private void EnsureNotClosed()
    {
        if (IsClosed)
            throw new DomainException($"La incidencia ya está {Label(Status)}: es un estado final.");
    }

    private static void EnsureRole(Actor actor, UserRole role, string action)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.Role != role)
            throw new ForbiddenActionException($"Solo un {role} puede {action}.");
    }

    // Los mensajes llegan al usuario: en su idioma, no con el nombre del enum
    private static string Label(IncidentStatus status) => status switch
    {
        IncidentStatus.Open => "Abierta",
        IncidentStatus.InReview => "En revisión",
        IncidentStatus.Resolved => "Resuelta",
        IncidentStatus.Discarded => "Descartada",
        _ => status.ToString(),
    };

    private void Record(string description, Actor by, string? comment, DateTimeOffset at) =>
        _events.Add(IncidentEvent.Create(Id, description, Status, by, comment, at));
}
