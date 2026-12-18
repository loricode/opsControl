using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Incidents;
using OpsControl.Infrastructure.Persistence;

namespace OpsControl.UnitTests.Persistence;

/// <summary>
/// Pruebas del modelo de EF Core. Construir el modelo no abre ninguna conexión:
/// se comprueba el mapeo sin base de datos. Las pruebas contra PostgreSQL real llegan con Testcontainers.
/// </summary>
public sealed class PersistenceModelTests : IDisposable
{
    private readonly OpsControlDbContext _context = new(
        new DbContextOptionsBuilder<OpsControlDbContext>()
            .UseNpgsql("Host=localhost;Database=modelo")
            .UseSnakeCaseNamingConvention()
            .Options,
        TimeProvider.System);

    private IEntityType Entity<T>() => _context.Model.FindEntityType(typeof(T))!;

    [Fact]
    public void TablesUseSnakeCasePluralNames()
    {
        Assert.Equal("import_batches", Entity<ImportBatch>().GetTableName());
        Assert.Equal("incident_events", Entity<IncidentEvent>().GetTableName());
    }

    [Fact]
    public void IdsAreNeverGeneratedByTheDatabase()
    {
        // El dominio crea los Guid v7; si EF los "generara", agregar un evento a una incidencia guardada fallaría
        foreach (var entity in _context.Model.GetEntityTypes())
            Assert.Equal(ValueGenerated.Never, entity.FindPrimaryKey()!.Properties[0].ValueGenerated);
    }

    [Fact]
    public void EnumsAreStoredAsText()
    {
        var status = Entity<Incident>().FindProperty(nameof(Incident.Status))!;

        // La convención de ConfigureConventions convierte el enum a texto de hasta 32 caracteres
        Assert.Equal(typeof(string), status.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Equal("character varying(32)", status.GetColumnType());
    }

    [Fact]
    public void CalculatedPropertiesAreNotColumns()
    {
        Assert.Null(Entity<ImportBatch>().FindProperty(nameof(ImportBatch.ValidRows)));
        Assert.Null(Entity<Incident>().FindProperty(nameof(Incident.IsClosed)));
    }

    [Fact]
    public void RawRowValuesAreJsonb()
    {
        var values = Entity<ImportRecord>().FindProperty(nameof(ImportRecord.Values))!;

        Assert.Equal("jsonb", values.GetColumnType());
    }

    [Fact]
    public void IncidentHistoryIsWrittenThroughItsPrivateField()
    {
        var events = Entity<Incident>().FindNavigation(nameof(Incident.Events))!;

        Assert.Equal("_events", events.FieldInfo!.Name);
    }

    public void Dispose() => _context.Dispose();
}
