using Microsoft.AspNetCore.Http.HttpResults;

namespace OpsControl.Api.Endpoints;

/// <summary>Con nombre propio: un tipo anónimo llega al contrato como "AnonymousTypeOfstringAndstring…".</summary>
public sealed record SystemInfo(string Name, string Version, string Environment);

internal static class SystemEndpoints
{
    public static IEndpointRouteBuilder MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/system/info", GetInfo).WithName("GetSystemInfo").WithTags("System");
        return app;
    }

    private static Ok<SystemInfo> GetInfo(IHostEnvironment env) => TypedResults.Ok(new SystemInfo(
        "OpsControl API",
        typeof(Program).Assembly.GetName().Version?.ToString() ?? "desconocida",
        env.EnvironmentName));
}
