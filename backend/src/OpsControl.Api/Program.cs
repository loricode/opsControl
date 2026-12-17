using OpsControl.Application;
using OpsControl.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); // errores con formato estándar RFC 9457

const string FrontendCors = "frontend";
builder.Services.AddCors(options => options.AddPolicy(FrontendCors, policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
          .AllowAnyHeader()
          .AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors(FrontendCors);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar  -> documentación interactiva
}

app.MapHealthChecks("/health");

app.MapGet("/api/system/info", (IHostEnvironment env) => new
{
    Name = "OpsControl API",
    Version = typeof(Program).Assembly.GetName().Version?.ToString(),
    Environment = env.EnvironmentName,
})
.WithName("GetSystemInfo")
.WithTags("System");

app.Run();

// Necesario para las pruebas de integración con WebApplicationFactory
public partial class Program;
