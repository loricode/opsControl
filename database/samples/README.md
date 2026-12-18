# Datos de ejemplo

Archivos con errores **controlados** para probar la importación, la validación y la conciliación.
Cada error corresponde a una regla de [`docs/requisitos.md`](../../docs/requisitos.md).

| Archivo | Qué contiene |
|---|---|
| `ventas_noviembre.csv` | 12 ventas · R1 en V-1003 (cliente vacío), R2 en V-1004 (31 de febrero), R3 en V-1005 (valor negativo), R4 en V-1002 (repetido), R5 en V-1009 (fecha futura) |
| `facturacion_noviembre.csv` | 11 facturas · C2: V-1008 no tiene factura · C3: F-2099 factura el pedido V-1099, que no existe · C4: V-1006 vale $2.100.000 en ventas y $2.000.000 en facturación · V-1007 difiere en $0,40, dentro de la tolerancia |
| `facturacion_noviembre.xlsx` | Las mismas 11 facturas en Excel, con fechas y valores como celdas con tipo (no texto): sirve para probar que CSV y Excel se leen igual |
| `ventas_10000.csv` | 10 000 ventas con **200** errores, 40 de cada regla (R1–R5), una fila de cada 50: sirve para medir el rendimiento de la importación |
| `generar_ventas_10000.cs` | El programa que genera `ventas_10000.csv`, siempre igual: `dotnet run generar_ventas_10000.cs` |

Resultado esperado de la conciliación: **una** diferencia de cada tipo (C2, C3, C4). Los pedidos V-1003, V-1004, V-1005 y V-1009
no se concilian porque ya tienen errores de validación (regla C5).
