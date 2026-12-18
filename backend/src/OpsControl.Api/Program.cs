using System.Text.Json.Serialization;
using OpsControl.Api.Auth;
using OpsControl.Api.Endpoints;
using OpsControl.Api.Errors;
using OpsControl.Application;
using OpsControl.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Quién hace la petición: provisional hasta el inicio de sesión (módulo 08)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentActor>();

builder.Services.AddOpenApi();
// Todos los errores salen como ProblemDetails (RFC 9457), con el traceId para buscarlos en los logs
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsDefaults.Apply);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// Validación integrada de .NET 10: lee los atributos de los records de entrada de los endpoints
builder.Services.AddValidation();

// Los enums viajan como texto en el JSON ("Sales"), igual que en la base de datos
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

const string FrontendCors = "frontend";
builder.Services.AddCors(options => options.AddPolicy(FrontendCors, policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
          .AllowAnyHeader()
          .AllowAnyMethod()));

var app = builder.Build();

// Opt-in explícito: docker-compose lo activa para que el perfil "full" arranque con el esquema creado
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    await app.Services.MigrateDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors(FrontendCors);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar  -> documentación interactiva
}

app.MapHealthChecks("/health");
app.MapDataSourceEndpoints();
app.MapImportEndpoints();
app.MapReconciliationEndpoints();
app.MapIncidentEndpoints();

app.MapGet("/api/system/info", (IHostEnvironment env) => new
{
    Name = "OpsControl API",
    Version = typeof(Program).Assembly.GetName().Version?.ToString(),
    Environment = env.EnvironmentName,
})
.WithName("GetSystemInfo")
.WithTags("System");

await app.RunAsync();

// Necesario para las pruebas de integración con WebApplicationFactory
public partial class Program;
