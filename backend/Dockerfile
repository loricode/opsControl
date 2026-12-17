# ---- Etapa 1: compilar ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiamos primero solo los .csproj para aprovechar la caché de capas al restaurar
COPY nuget.config ./
COPY backend/Directory.Build.props backend/OpsControl.slnx ./
COPY backend/src/OpsControl.Domain/*.csproj         src/OpsControl.Domain/
COPY backend/src/OpsControl.Application/*.csproj    src/OpsControl.Application/
COPY backend/src/OpsControl.Infrastructure/*.csproj src/OpsControl.Infrastructure/
COPY backend/src/OpsControl.Api/*.csproj            src/OpsControl.Api/
RUN dotnet restore src/OpsControl.Api/OpsControl.Api.csproj

COPY backend/src/ src/
RUN dotnet publish src/OpsControl.Api/OpsControl.Api.csproj -c Release -o /app --no-restore

# ---- Etapa 2: ejecutar (imagen pequeña, sin SDK, usuario no root) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "OpsControl.Api.dll"]
