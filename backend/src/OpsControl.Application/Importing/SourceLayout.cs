using OpsControl.Domain.Sources;

namespace OpsControl.Application.Importing;

/// <summary>
/// Las columnas que debe traer el archivo de cada tipo de fuente (docs/requisitos.md) y cuál es la clave
/// para conciliar: el número de pedido (C1). Mientras haya dos formatos fijos, vive en código y se prueba;
/// si algún día cada fuente trae columnas distintas, se mueve a la configuración de la fuente.
/// R1 dice qué columnas no pueden venir vacías (el vendedor sí puede faltar); R2, R3 y R5 saben cuál es la fecha y cuál el valor.
/// </summary>
public sealed record SourceLayout(string KeyColumn, IReadOnlyList<string> Columns, IReadOnlyList<string> RequiredColumns)
{
    public string DateColumn { get; } = "fecha";

    public string AmountColumn { get; } = "valor";

    public static SourceLayout Sales { get; } =
        new("pedido", ["pedido", "fecha", "cliente", "vendedor", "valor"], ["pedido", "fecha", "cliente", "valor"]);

    public static SourceLayout Billing { get; } =
        new("pedido", ["factura", "pedido", "fecha", "valor"], ["factura", "pedido", "fecha", "valor"]);

    public static SourceLayout For(SourceKind kind) => kind switch
    {
        SourceKind.Sales => Sales,
        SourceKind.Billing => Billing,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Tipo de fuente sin columnas definidas."),
    };

    public IReadOnlyList<string> MissingColumns(IReadOnlyList<string> headers) =>
        [.. Columns.Where(column => !headers.Contains(column))];

    /// <summary>Solo las columnas de la fuente: una columna extra del archivo no llega a la base.</summary>
    public IReadOnlyDictionary<string, string> Pick(IReadOnlyDictionary<string, string> values) =>
        Columns.ToDictionary(column => column, column => values.GetValueOrDefault(column, string.Empty));
}
