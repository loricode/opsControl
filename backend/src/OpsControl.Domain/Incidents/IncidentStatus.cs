namespace OpsControl.Domain.Incidents;

/// <summary>Abierta → En revisión → Resuelta o Descartada. Resuelta y Descartada son finales.</summary>
public enum IncidentStatus
{
    Open,
    InReview,
    Resolved,
    Discarded,
}
