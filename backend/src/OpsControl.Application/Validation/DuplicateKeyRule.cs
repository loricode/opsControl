using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>
/// R4: el número de pedido no se repite dentro del lote. La primera aparición es válida; las siguientes
/// son el error, y citan la fila original para que el analista vea las dos.
/// No hereda de RowRule: para saber si un pedido se repite hay que recordar los anteriores.
/// </summary>
public sealed class DuplicateKeyRule : IValidationRule
{
    public string Code => "R4";

    public string Description => "El número de pedido no se repite dentro del mismo lote.";

    public IEnumerable<RuleViolation> Check(IReadOnlyList<ImportRecord> records, ValidationContext context)
    {
        // Un diccionario: una pasada, no comparar cada fila con todas las anteriores.
        // Sin distinguir mayúsculas: "v-1002" y "V-1002" son el mismo pedido escrito a mano
        var firstRow = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var record in records)
        {
            if (record.Key.Length == 0)
                continue; // es R1
            if (!firstRow.TryAdd(record.Key, record.RowNumber))
                yield return new(record, context.Layout.KeyColumn, record.Key, $"El pedido {record.Key} ya aparece en la fila {firstRow[record.Key]}.");
        }
    }
}
