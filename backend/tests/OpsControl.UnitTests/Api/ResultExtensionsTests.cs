using OpsControl.Api.Errors;
using OpsControl.Application.Common;

namespace OpsControl.UnitTests.Api;

public class ResultExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Validation, 400)]
    public void EachErrorTypeHasItsHttpStatus(ErrorType type, int expectedStatus)
    {
        var problem = new AppError("sources.test", "Mensaje", type).ToProblem();

        Assert.Equal(expectedStatus, problem.StatusCode);
        Assert.Equal("Mensaje", problem.ProblemDetails.Detail);
        // El código estable viaja como extensión para que el frontend no dependa del texto
        Assert.Equal("sources.test", problem.ProblemDetails.Extensions["code"]);
    }
}
