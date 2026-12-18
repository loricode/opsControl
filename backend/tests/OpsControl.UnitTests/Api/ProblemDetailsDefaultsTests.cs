using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpsControl.Api.Errors;

namespace OpsControl.UnitTests.Api;

public class ProblemDetailsDefaultsTests
{
    [Fact]
    public void EveryProblemCarriesTheTraceId()
    {
        var context = ContextFor(new ProblemDetails { Status = 404 });

        ProblemDetailsDefaults.Apply(context);

        Assert.Equal("abc-123", context.ProblemDetails.Extensions["traceId"]);
    }

    [Fact]
    public void ValidationProblemsGetTheSpanishTitle()
    {
        var context = ContextFor(new HttpValidationProblemDetails());

        ProblemDetailsDefaults.Apply(context);

        Assert.Equal("Hay datos inválidos en la solicitud.", context.ProblemDetails.Title);
    }

    [Fact]
    public void BodyTooLargeFromKestrelIsExplainedInSpanish()
    {
        var context = ContextFor(new ProblemDetails { Status = 413, Title = "Content Too Large" });

        ProblemDetailsDefaults.Apply(context);

        Assert.Equal("Solicitud demasiado grande", context.ProblemDetails.Title);
    }

    [Fact]
    public void ServerErrorsAreInSpanishWithoutInternalDetails()
    {
        var context = ContextFor(new ProblemDetails { Status = 500, Title = "An error occurred while processing your request." });

        ProblemDetailsDefaults.Apply(context);

        Assert.Equal("Error interno del servidor", context.ProblemDetails.Title);
        Assert.DoesNotContain("Exception", context.ProblemDetails.Detail, StringComparison.Ordinal);
    }

    private static ProblemDetailsContext ContextFor(ProblemDetails problem) =>
        new() { HttpContext = new DefaultHttpContext { TraceIdentifier = "abc-123" }, ProblemDetails = problem };
}
