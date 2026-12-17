-- Se ejecuta una sola vez, cuando PostgreSQL crea el volumen de datos (docker-entrypoint-initdb.d).
-- El esquema (tablas, índices) lo crean las migraciones de EF Core; aquí solo va lo que EF Core no gestiona.

-- Búsqueda por similitud de texto (p. ej. buscar incidencias por descripción con errores de tipeo)
CREATE EXTENSION IF NOT EXISTS pg_trgm;

-- Texto sin distinguir mayúsculas/minúsculas (correos de usuarios)
CREATE EXTENSION IF NOT EXISTS citext;
