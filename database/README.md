# Base de datos · OpsControl

PostgreSQL 17 en Docker (servicio `db` de `docker-compose.yml`).

| Carpeta | Contenido |
|---|---|
| `init/` | Scripts que PostgreSQL ejecuta **una sola vez**, al crear el volumen (extensiones, configuración). Se ejecutan en orden alfabético |
| `migrations/` | Scripts SQL idempotentes generados desde las migraciones de EF Core, para revisar o aplicar sin la API |

El esquema lo define EF Core (`backend/src/OpsControl.Infrastructure/Persistence`). Para exportar el script de las migraciones:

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
