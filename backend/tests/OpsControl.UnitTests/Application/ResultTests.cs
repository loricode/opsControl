using OpsControl.Application.Common;

namespace OpsControl.UnitTests.Application;

public class ResultTests
{
    [Fact]
    public void ValueConvertsToSuccess()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void ErrorConvertsToFailureAndHasNoValue()
    {
        Result<int> result = AppError.NotFound("x.not_found", "No existe");

        Assert.False(result.IsSuccess);
        // Leer el valor de un fallo es un error de programación, no un dato vacío
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
