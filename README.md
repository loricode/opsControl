# OpsControl · Centro de control de operaciones

Aplicación empresarial que importa datos de distintos sistemas (CSV/Excel), los valida, concilia fuentes,
convierte los problemas en incidencias gestionables y muestra indicadores y reportes.

Proyecto del curso en video **"Full Stack empresarial con IA"**.

## Requisitos
- .NET 10 SDK · Node.js 24 LTS · Docker Desktop

## Arrancar en desarrollo
```sh
docker compose up -d                                   # PostgreSQL
cd backend && dotnet run --project src/OpsControl.Api  # API  → http://localhost:5080/scalar
cd frontend && npm install && npm run dev              # Web  → http://localhost:5173
```

## Pruebas y tipos
```sh
cd backend && dotnet test        # necesita Docker: levanta un PostgreSQL desechable
cd frontend && npm test          # Vitest, sin API ni base de datos
cd frontend && npm run api:types # regenera los tipos desde la API encendida
```

## Todo en Docker
```sh
docker compose --profile full up -d --build            # → http://localhost:8081
```

## Base de datos
Scripts de inicialización y migraciones SQL en [database/](database/).

## Stack
.NET 10 · ASP.NET Core Minimal APIs · EF Core 10 · PostgreSQL 17 · React 19 · TypeScript · MUI 9 · TanStack Query · Docker
