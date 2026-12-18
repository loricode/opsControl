using OpsControl.Application.Validation;
using OpsControl.Domain.Importing;

namespace OpsControl.UnitTests.Validation;

/// <summary>Datos de prueba: una fila de ventas válida que cada prueba estropea en una sola columna.</summary>
internal static class Rules
{
    public static ValidationEngine Engine() =>
        new([new RequiredFieldsRule(), new DateFormatRule(), new AmountRangeRule(), new DuplicateKeyRule(), new FutureDateRule()]);

    public static ImportRecord Row(
        int number,
        string pedido = "V-1001",
        string fecha = "2026-11-03",
        string cliente = "Ferretería El Sol",
        string vendedor = "Ana R.",
        string valor = "1250000") =>
        ImportRecord.Create(Guid.CreateVersion7(), number, pedido, new Dictionary<string, string>
        {
            ["pedido"] = pedido,
            ["fecha"] = fecha,
            ["cliente"] = cliente,
            ["vendedor"] = vendedor,
            ["valor"] = valor,
        });
}
