namespace OpsControl.Domain.Sources;

/// <summary>Qué tipo de datos trae una fuente. La conciliación cruza ventas contra facturación.</summary>
public enum SourceKind
{
    Sales,
    Billing,
}
