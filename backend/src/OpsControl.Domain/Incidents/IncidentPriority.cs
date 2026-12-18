namespace OpsControl.Domain.Incidents;

/// <summary>Qué atender primero. La calcula <see cref="IncidentFactory"/>; nadie la elige a mano.</summary>
public enum IncidentPriority
{
    Low,
    Medium,
    High,
}
