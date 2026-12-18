using OpsControl.Domain.Common;

namespace OpsControl.Domain.Importing;

/// <summary>
/// Una fila del archivo tal como llegó. Guardamos los valores crudos (texto) porque una fila inválida
/// —una fecha 2026-02-31, un valor vacío— también hay que poder mostrarla y corregirla en el origen.
/// </summary>
public sealed class ImportRecord : Entity
{
    private ImportRecord() { }

    public Guid ImportBatchId { get; private set; }
    public int RowNumber { get; private set; }

    /// <summary>La clave de negocio para conciliar (C1): el número de pedido.</summary>
    public string Key { get; private set; } = string.Empty;

    public IReadOnlyDictionary<string, string> Values { get; private set; } = new Dictionary<string, string>();
    public bool HasErrors { get; private set; }

    public static ImportRecord Create(Guid importBatchId, int rowNumber, string key, IReadOnlyDictionary<string, string> values)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(rowNumber, 1);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(values);

        return new ImportRecord { ImportBatchId = importBatchId, RowNumber = rowNumber, Key = key.Trim(), Values = values };
    }

    // C5: una fila con errores de validación queda fuera de la conciliación
    public void MarkWithErrors() => HasErrors = true;
}
