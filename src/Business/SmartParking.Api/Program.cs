using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using SmartParking.Api.Endpoints;
using SmartParking.Api.Infrastructure;
using SmartParking.Business;
using SmartParking.Business.Options;
using SmartParking.Business.Services;
using SmartParking.Contracts;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Parking")
    ?? throw new InvalidOperationException("Connection string 'Parking' is missing.");

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var jwtKeyBytes = Encoding.UTF8.GetBytes(jwtOptions.Key ?? string.Empty);
if (jwtKeyBytes.Length < 32)
{
    throw new InvalidOperationException("Configuration value 'JWT:Key' must be set and at least 32 UTF-8 bytes long.");
}

builder.Services.AddParkingBusiness(connectionString, jwtOptions);
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtKeyBytes),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await app.Services.InitializeParkingDatabaseAsync();
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapScalarApiReference(); // interactive API docs at /scalar

app.MapGet("/health", async (ISystemStatusService status, CancellationToken ct) =>
        TypedResults.Ok(await status.GetHealthAsync(ct)))
    .WithName("GetHealth")
    .WithTags("System")
    .WithSummary("Reports API and database connectivity.")
    .Produces<HealthDto>();

app.MapAuthEndpoints();
app.MapParkingEndpoints();

app.Run();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program;
