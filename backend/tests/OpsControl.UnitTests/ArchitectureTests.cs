using OpsControl.Application;
using OpsControl.Domain.Common;

namespace OpsControl.UnitTests;

/// <summary>
/// La regla de dependencias de Clean Architecture, convertida en prueba:
/// si alguien agrega una referencia prohibida, las pruebas fallan.
/// </summary>
public class ArchitectureTests
{
    // El dominio no conoce otras capas, ni la base de datos, ni la web
    private static readonly string[] ForbiddenForDomain = ["OpsControl", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore"];

    [Fact]
    public void DomainReferencesNoOtherLayerNorFramework()
    {
        var references = typeof(Entity).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        foreach (var name in references)
            Assert.DoesNotContain(ForbiddenForDomain, prefix => name.StartsWith(prefix, StringComparison.Ordinal));
    }

    [Fact]
    public void ApplicationDependsOnlyOnDomain()
    {
        var references = typeof(DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.DoesNotContain("OpsControl.Infrastructure", references);
        Assert.DoesNotContain("OpsControl.Api", references);
    }
}
