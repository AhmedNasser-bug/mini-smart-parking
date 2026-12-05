using Scalar.AspNetCore;
using SmartParking.Business;
using SmartParking.Business.Services;
using SmartParking.Contracts;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Parking")
    ?? throw new InvalidOperationException("Connection string 'Parking' is missing.");

builder.Services.AddParkingBusiness(connectionString);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await app.Services.InitializeParkingDatabaseAsync();
}

app.UseExceptionHandler();
app.MapOpenApi();
app.MapScalarApiReference(); // interactive API docs at /scalar

app.MapGet("/health", async (ISystemStatusService status, CancellationToken ct) =>
        TypedResults.Ok(await status.GetHealthAsync(ct)))
    .WithName("GetHealth")
    .WithTags("System")
    .WithSummary("Reports API and database connectivity.")
    .Produces<HealthDto>();

// Phase 1+: /api/auth/*, /api/slots, /api/reservations (see docs/index.html, "API").

app.Run();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program;
