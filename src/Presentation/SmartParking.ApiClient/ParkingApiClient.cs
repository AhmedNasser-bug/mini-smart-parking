using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartParking.Contracts;

namespace SmartParking.ApiClient;

/// <summary>The only way the presentation tier talks to the backend.</summary>
public interface IParkingApiClient
{
    /// <summary>Calls <c>GET /health</c>. Returns null when the API is unreachable.</summary>
    Task<HealthDto?> GetHealthAsync(CancellationToken ct = default);
}

internal sealed class ParkingApiClient(HttpClient http) : IParkingApiClient
{
    public async Task<HealthDto?> GetHealthAsync(CancellationToken ct = default)
    {
        try
        {
            return await http.GetFromJsonAsync<HealthDto>("health", ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or NotSupportedException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}

public static class ApiClientServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IParkingApiClient"/> as a typed HttpClient pointing at the API.</summary>
    public static IServiceCollection AddParkingApiClient(this IServiceCollection services, Uri baseAddress)
    {
        services.AddHttpClient<IParkingApiClient, ParkingApiClient>(c =>
        {
            c.BaseAddress = baseAddress;
            c.Timeout = TimeSpan.FromSeconds(10);
        });
        return services;
    }
}
