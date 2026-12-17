using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SmartParking.Contracts;

namespace SmartParking.Api.Tests;

public class HealthEndpointTests(HealthEndpointTests.ApiFactory factory) : IClassFixture<HealthEndpointTests.ApiFactory>
{
    /// <summary>Runs the API in-memory against an unreachable database (no Docker needed).</summary>
    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Parking", "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1");
            builder.UseSetting("Database:AutoMigrate", "false");
            builder.UseSetting("JWT:Key", "test-only-signing-key-at-least-32-chars-long!");
        }
    }

    [Fact]
    public async Task Health_returns_ok_and_reports_api_healthy()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");
        var health = await response.Content.ReadFromJsonAsync<HealthDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(health);
        Assert.Equal(HealthDto.Healthy, health.Api);
    }

    [Fact]
    public async Task Health_reports_database_unhealthy_when_db_is_unreachable()
    {
        var client = factory.CreateClient();

        var health = await client.GetFromJsonAsync<HealthDto>("/health");

        Assert.Equal(HealthDto.Unhealthy, health!.Database);
    }

    [Fact]
    public async Task OpenApi_document_is_served()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
