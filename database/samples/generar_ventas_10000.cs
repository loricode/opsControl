// Genera ventas_10000.csv: 10 000 ventas con exactamente 200 errores, 40 de cada regla R1–R5.
// Uso: dotnet run generar_ventas_10000.cs   (un archivo .cs se ejecuta solo desde .NET 10)
// Es determinista: el mismo archivo cada vez, para que las mediciones se puedan comparar.
using System.Globalization;
using System.Text;

string[] clientes = ["Ferretería El Sol", "Andina S.A.S.", "Café del Valle", "Textiles Norte", "La Pradera", "Distribuidora Caribe", "Panadería San José", "Hotel Mirador"];
string[] vendedores = ["Ana R.", "Luis M.", "Sara G."];

var csv = new StringBuilder("pedido,fecha,cliente,vendedor,valor\n");
for (var i = 1; i <= 10_000; i++)
{
    var pedido = $"V-{100_000 + i}";
    var fecha = new DateOnly(2026, 11, 1).AddDays(i % 30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    var cliente = clientes[i % clientes.Length];
    var valor = (50_000 + i * 37 % 2_000_000).ToString(CultureInfo.InvariantCulture);

    // Una fila de cada 50 trae un error; la regla va rotando: 200 errores, 40 por regla
    if (i % 50 == 25)
    {
        switch (i / 50 % 5)
        {
            case 0: cliente = ""; break;                          // R1: obligatorio vacío
            case 1: fecha = "2026-11-31"; break;                  // R2: noviembre tiene 30 días
            case 2: valor = "-" + valor; break;                   // R3: valor negativo
            case 3: pedido = $"V-{100_000 + i - 1}"; break;       // R4: repite el pedido de la fila anterior
            case 4: fecha = "2062-11-05"; break;                  // R5: 2026 con los dígitos cambiados
        }
    }

    csv.Append(CultureInfo.InvariantCulture, $"{pedido},{fecha},{cliente},{vendedores[i % vendedores.Length]},{valor}\n");
}

File.WriteAllText("ventas_10000.csv", csv.ToString(), new UTF8Encoding(false));
Console.WriteLine("ventas_10000.csv: 10 000 filas, 200 con error (40 por regla).");
