# OpsControl · Requisitos del proceso de negocio

> Versión 1 · Módulo 01. Este documento describe **qué** debe hacer OpsControl, no **cómo**.
> Cada regla tiene un código (R1, C1…) para poder citarla en pruebas, incidencias y commits.

## 1. El problema

Una empresa recibe datos de varios sistemas (punto de venta, ERP de facturación, bodega). Los archivos llegan
incompletos, duplicados o inconsistentes, y hoy una persona los revisa a mano en Excel: unas 4 horas al día.
OpsControl automatiza esa revisión y deja trazabilidad de cada problema hasta que se resuelve.

## 2. Actores

| Actor | Qué hace en OpsControl |
|---|---|
| **Analista** | Importa archivos, revisa los errores detectados y resuelve las incidencias que tiene asignadas |
| **Supervisor** | Asigna incidencias, aprueba o descarta resoluciones, consulta indicadores y exporta reportes |
| **Administrador** | Configura fuentes de datos, reglas de validación, usuarios y roles |

## 3. El proceso

```
Importar → Validar → Conciliar → Resolver → Medir y reportar
(analista)  (sistema)  (sistema)   (analista y   (supervisor)
                                    supervisor)
```

1. **Importar.** El analista sube un archivo CSV o Excel de una fuente configurada. El sistema crea un lote y lo procesa en segundo plano.
2. **Validar.** Cada fila pasa por las reglas de validación (sección 6). Cada falla se guarda con la regla, la fila y el valor.
3. **Conciliar.** Se comparan dos fuentes (por ejemplo, ventas contra facturación) con las reglas de la sección 7.
4. **Resolver.** Cada error de validación o diferencia de conciliación se convierte en una incidencia con responsable, estado e historial.
5. **Medir y reportar.** El supervisor ve indicadores (registros procesados, errores, pendientes, tiempo medio de resolución) y exporta reportes a Excel y PDF.

## 4. Historias de usuario

| Código | Historia |
|---|---|
| HU-01 | Como **analista**, quiero **subir el archivo de ventas del día**, para **que el sistema lo revise sin hacerlo yo a mano**. |
| HU-02 | Como **analista**, quiero **ver cada error con su fila, su columna y la regla que falló**, para **corregirlo en el sistema de origen**. |
| HU-03 | Como **analista**, quiero **conciliar ventas contra facturación**, para **encontrar ventas sin factura y facturas sin venta**. |
| HU-04 | Como **supervisor**, quiero **asignar cada incidencia a un analista**, para **que todo problema tenga un responsable**. |
| HU-05 | Como **analista**, quiero **cambiar el estado de una incidencia y dejar un comentario**, para **que quede el historial de lo que hice**. |
| HU-06 | Como **supervisor**, quiero **ver los indicadores del mes**, para **saber si la calidad de los datos mejora**. |
| HU-07 | Como **supervisor**, quiero **exportar las incidencias a Excel o PDF**, para **presentarlas en la reunión semanal**. |
| HU-08 | Como **administrador**, quiero **activar o desactivar reglas por fuente**, para **adaptar la validación a cada sistema**. |

## 5. Criterios de aceptación

### HU-01 · Importar un archivo

- **Dado** un archivo CSV de una fuente configurada, **cuando** el analista lo sube, **entonces** se crea un lote en estado `Pendiente` y el usuario recibe su identificador de inmediato, sin esperar el procesamiento.
- **Dado** un lote `Pendiente`, **cuando** termina el procesamiento, **entonces** pasa a `Procesado` con el total de filas, filas válidas y filas con error.
- **Dado** un archivo con columnas que no coinciden con la fuente, **cuando** se procesa, **entonces** el lote pasa a `Rechazado` con un mensaje que nombra las columnas faltantes.
- **Dado** un archivo vacío o de más de 20 MB, **cuando** se sube, **entonces** se rechaza antes de crear el lote.

### HU-02 · Ver los errores

- **Dado** un lote `Procesado`, **cuando** el analista abre su detalle, **entonces** ve cada error con número de fila, columna, valor recibido y código de regla (R1–R5).
- **Dado** que una fila incumple dos reglas, **cuando** se valida, **entonces** se registran **dos** errores, uno por regla.

### HU-03 · Conciliar

- **Dado** un lote de ventas y uno de facturación del mismo periodo, **cuando** se concilian, **entonces** cada diferencia queda clasificada como C2, C3 o C4.
- **Dado** que el valor de la venta y el de la factura difieren en $1 o menos, **cuando** se concilian, **entonces** **no** se reporta diferencia (tolerancia por redondeo).

### HU-04 · Asignar responsables

- **Dado** un error de validación o una diferencia de conciliación, **cuando** el sistema lo detecta, **entonces** abre una incidencia con su prioridad, sin que nadie la cree a mano.
- **Dado** que una diferencia ya tiene una incidencia activa (misma regla y mismo pedido), **cuando** se concilia otra vez, **entonces** **no** se abre otra.
- **Dado** un analista, **cuando** intenta asignar una incidencia, **entonces** el sistema lo rechaza: solo asigna el supervisor.

### HU-05 · Cambiar el estado de una incidencia

- **Dado** una incidencia `Abierta`, **cuando** el analista la pasa a `En revisión`, **entonces** queda registrado quién, cuándo y el comentario.
- **Dado** una incidencia `Resuelta` o `Descartada`, **cuando** alguien intenta cambiarla de estado, **entonces** el sistema lo rechaza.

## 6. Reglas de validación (archivo de ventas)

| Código | Regla | Válido | Inválido |
|---|---|---|---|
| **R1** | Obligatorio: `pedido`, `fecha`, `cliente` y `valor` no pueden estar vacíos | `Andina S.A.S.` | *(vacío)* |
| **R2** | Fecha real en formato `AAAA-MM-DD` | `2026-11-03` | `2026-02-31`, `03/11/2026` |
| **R3** | El valor es un número mayor que 0 y como máximo 100.000.000 | `830000` | `-40000`, `0`, `abc` |
| **R4** | El número de pedido no se repite dentro del mismo lote | `V-1001` una vez | `V-1002` dos veces |
| **R5** | La fecha no es posterior a la fecha de importación | `2026-11-30` | `2027-01-15` |

## 7. Reglas de conciliación (ventas contra facturación)

| Código | Regla |
|---|---|
| **C1** | La clave de cruce es el número de pedido: `pedido` en ventas y `pedido` en facturación |
| **C2** | Venta sin factura: el pedido existe en ventas y no en facturación |
| **C3** | Factura sin venta: el pedido existe en facturación y no en ventas |
| **C4** | Valor distinto: el pedido existe en ambas y los valores difieren en más de $1 |
| **C5** | Los pedidos con errores de validación (R1–R5) quedan fuera de la conciliación en **ambas** fuentes: ya tienen su propia incidencia |

## 8. Estados de una incidencia

```
Abierta → En revisión → Resuelta
                     ↘ Descartada
```

Solo el supervisor puede descartar. `Resuelta` y `Descartada` son estados finales.

### Prioridad

La calcula el sistema; nadie la elige a mano.

| Prioridad | Cuándo |
|---|---|
| **Alta** | Diferencia de conciliación con $100.000 o más en juego (en C4, lo que separa los dos valores) |
| **Media** | Las demás diferencias, y los errores R1, R2, R3 y R5: dejan el pedido fuera de la conciliación |
| **Baja** | R4: el pedido repetido ya se concilia con su primera fila |

## 9. Fuera de alcance (versión 1)

- Conectarse directamente al ERP o al punto de venta: los datos llegan siempre como archivo.
- Corregir datos automáticamente: OpsControl detecta y gestiona, la corrección se hace en el sistema de origen.
- Varias empresas en una misma instalación.

## 10. Datos de ejemplo

En `database/samples/` hay archivos con errores **controlados**: cada error corresponde a una regla de este documento
y servirá como caso de prueba en los módulos siguientes.

| Archivo | Filas | Errores sembrados |
|---|---|---|
| `ventas_noviembre.csv` | 12 | R1 (V-1003), R2 (V-1004), R3 (V-1005), R4 (V-1002 repetido), R5 (V-1009) |
| `facturacion_noviembre.csv` | 11 | C2 (V-1008 sin factura), C3 (F-2099 con pedido V-1099), C4 (V-1006: $2.100.000 vs. $2.000.000) y un caso dentro de la tolerancia (V-1007: diferencia de $0,40, **no** es diferencia) |
