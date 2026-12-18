using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using OpsControl.Api.Errors;
using OpsControl.Application.Common;
using OpsControl.Domain.Common;

namespace OpsControl.UnitTests.Api;

public class ApiExceptionHandlerTests
{
    private readonly CapturingProblemDetailsService _problems = new();
    private readonly ApiExceptionHandler _handler;

    public ApiExceptionHandlerTests() => _handler = new ApiExceptionHandler(_problems, NullLogger<ApiExceptionHandler>.Instance);

    [Fact]
    public async Task BrokenDomainRuleIsAConflict()
    {
        var context = new DefaultHttpContext();

        var handled = await _handler.TryHandleAsync(context, new DomainException("La incidencia ya está cerrada."), default);

        Assert.True(handled);
        Assert.Equal(409, context.Response.StatusCode);
        Assert.Equal("La incidencia ya está cerrada.", _problems.Written!.ProblemDetails.Detail);
    }

    [Fact]
    public async Task UnreadableBodyIsABadRequestNotAServerError()
    {
        // Así llega un enum desconocido ("kind": "Inventory"): antes salía como 500
        var context = new DefaultHttpContext();

        var handled = await _handler.TryHandleAsync(context, new BadHttpRequestException("Failed to read parameter"), default);

        Assert.True(handled);
        Assert.Equal(400, context.Response.StatusCode);
    }

    [Fact]
    public async Task UntranslatedDuplicateIsAConflict()
    {
        var context = new DefaultHttpContext();

        var handled = await _handler.TryHandleAsync(context, new DuplicateKeyException("Valor repetido"), default);

        Assert.True(handled);
        Assert.Equal(409, context.Response.StatusCode);
    }

    [Fact]
    public async Task UnexpectedErrorsAreLeftToTheGenericHandler()
    {
        var handled = await _handler.TryHandleAsync(new DefaultHttpContext(), new InvalidOperationException("boom"), default);

        Assert.False(handled);
        Assert.Null(_problems.Written);
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetailsContext? Written { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            Written = context;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            Written = context;
            return ValueTask.FromResult(true);
        }
    }
}
