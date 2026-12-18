# Base de datos · OpsControl

PostgreSQL 17 en Docker (servicio `db` de `docker-compose.yml`).

| Carpeta | Contenido |
|---|---|
| `init/` | Scripts que PostgreSQL ejecuta **una sola vez**, al crear el volumen (extensiones, configuración). Se ejecutan en orden alfabético |
| `migrations/` | Scripts SQL idempotentes generados desde las migraciones de EF Core, para revisar o aplicar sin la API |

El esquema lo define EF Core (`backend/src/OpsControl.Infrastructure/Persistence`). La herramienta `dotnet-ef` está fijada en la versión 10 en `backend/dotnet-tools.json`; después de clonar, instálala con `dotnet tool restore`.

Aplicar las migraciones a la base de datos de Docker:

```sh
cd backend
dotnet tool restore
dotnet ef database update -p src/OpsControl.Infrastructure -s src/OpsControl.Api
```

Exportar el script de las migraciones (`migrations/opscontrol.sql`, idempotente: se puede ejecutar varias veces):

```sh
cd backend
dotnet ef migrations script --idempotent -p src/OpsControl.Infrastructure -s src/OpsControl.Api -o ../database/migrations/opscontrol.sql
```

Reaplicar los scripts de `init/` (borra los datos):

```sh
docker compose down -v && docker compose up -d
```

Conectarse con psql:

```sh
docker compose exec db psql -U opscontrol -d opscontrol
```
