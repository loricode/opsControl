using OpsControl.Domain.Common;
using OpsControl.Domain.Sources;

namespace OpsControl.UnitTests.Domain;

public class DataSourceTests
{
    [Fact]
    public void CodeIsNormalizedToUppercase()
    {
        var source = DataSource.Create(" ventas ", "ERP de ventas", SourceKind.Sales);

        Assert.Equal("VENTAS", source.Code);
    }

    [Fact]
    public void SameRuleCannotBeAddedTwice()
    {
        var source = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);
        source.AddRule("R1", "Campos obligatorios");

        Assert.Throws<DomainException>(() => source.AddRule("r1", "Otra vez"));
    }

    [Fact]
    public void RuleCanBeDisabledPerSource()
    {
        // HU-08: activar o desactivar reglas por fuente
        var source = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);
        var rule = source.AddRule("R5", "Sin fechas futuras");

        rule.Disable();

        Assert.False(rule.IsEnabled);
        Assert.Equal(source.Id, rule.DataSourceId);
    }

    [Fact]
    public void RenameKeepsTheCode()
    {
        var source = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);

        source.Rename("  ERP comercial ");

        Assert.Equal("ERP comercial", source.Name);
        Assert.Equal("VENTAS", source.Code);
    }

    [Fact]
    public void DeactivatedSourceCanBeActivatedAgain()
    {
        var source = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);

        source.Deactivate();
        Assert.False(source.IsActive);

        source.Activate();
        Assert.True(source.IsActive);
    }
}
