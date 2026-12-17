using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartParking.Contracts;

namespace SmartParking.ApiClient;

/// <summary>The only way the presentation tier talks to the backend.</summary>
public interface IParkingApiClient
{
    /// <summary>Calls <c>GET /health</c>. Returns null when the API is unreachable.</summary>
    Task<HealthDto?> GetHealthAsync(CancellationToken ct = default);

    Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SlotDto>> GetSlotsAsync(string? zone = null, CancellationToken ct = default);
    Task<ReservationDto?> GetActiveReservationAsync(CancellationToken ct = default);
    Task<ApiResult<ReservationDto>> ReserveSlotAsync(int slotId, CancellationToken ct = default);
    Task<ApiResult> ReleaseReservationAsync(int reservationId, CancellationToken ct = default);
}

internal sealed class ParkingApiClient(HttpClient http, IAuthSession session) : IParkingApiClient
{
    public async Task<HealthDto?> GetHealthAsync(CancellationToken ct = default)
    {
        try
        {
            return await http.GetFromJsonAsync<HealthDto>("health", ct);
        }
        catch (Exception ex) when (IsTransientOrFormatError(ex))
        {
            return null;
        }
    }

    public async Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/auth/register", request, ct);
            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(ct);
                if (payload is not null)
                {
                    session.SetSession(payload, request.Email);
                    return ApiResult<AuthResponse>.Ok(payload);
                }
            }

            return ApiResult<AuthResponse>.Fail(
                await ReadProblemMessageAsync(response, "Registration failed.", ct),
                (int)response.StatusCode);
        }
        catch (Exception ex) when (IsTransientOrFormatError(ex))
        {
            return ApiResult<AuthResponse>.Fail("Unable to reach the parking API. Please try again.");
        }
    }

    public async Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/auth/login", request, ct);
            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(ct);
                if (payload is not null)
                {
                    session.SetSession(payload, request.Email);
                    return ApiResult<AuthResponse>.Ok(payload);
                }
            }

            return ApiResult<AuthResponse>.Fail(
                await ReadProblemMessageAsync(response, "Invalid email or password.", ct),
                (int)response.StatusCode);
        }
        catch (Exception ex) when (IsTransientOrFormatError(ex))
        {
            return ApiResult<AuthResponse>.Fail("Unable to reach the parking API. Please try again.");
        }
    }

    public async Task<IReadOnlyList<SlotDto>> GetSlotsAsync(string? zone = null, CancellationToken ct = default)
    {
        try
        {
            var path = string.IsNullOrWhiteSpace(zone)
                ? "api/slots"
                : $"api/slots?zone={Uri.EscapeDataString(zone.Trim())}";

            return await http.GetFromJsonAsync<List<SlotDto>>(path, ct) ?? [];
        }
        catch (Exception ex) when (IsTransientOrFormatError(ex))
        {
            return [];
        }
    }

    public async Task<ReservationDto?> GetActiveReservationAsync(CancellationToken ct = default)
    {
        if (!session.IsAuthenticated)
        {
            return null;
        }

        try
        {
            using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/reservations/active");
            using var response = await http.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                session.Clear();
                return null;
            }

            if (response.StatusCode == HttpStatusCode.NoContent || !response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content.ReadFromJsonAsync<ReservationDto>(ct);
        }
        catch (Exception ex) when (IsTransientOrFormatError(ex))
        {
            return null;
        }
    }

    public async Task<ApiResult<ReservationDto>> ReserveSlotAsync(int slotId, CancellationToken ct = default)
    {
        if (!session.IsAuthenticated)
        {
            return ApiResult<ReservationDto>.Fail("Please sign in to reserve a parking slot.", 401);
        }

        try
        {
            using var request = CreateAuthorizedRequest(HttpMethod.Post, "api/reservations");
            request.Content = JsonContent.Create(new ReserveSlotRequest(slotId));
            using var response = await http.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                session.Clear();
                return ApiResult<ReservationDto>.Fail("Your session expired. Please sign in again.", 401);
            }

            if (response.IsSuccessStatusCode)
            {
                var created = await response.Content.ReadFromJsonAsync<ReservationDto>(ct);
                if (created is not null)
                {
                    return ApiResult<ReservationDto>.Ok(created);
                }
            }

            return ApiResult<ReservationDto>.Fail(
                await ReadProblemMessageAsync(response, "Could not reserve this slot.", ct),
                (int)response.StatusCode);
        }
        catch (Exception ex) when (IsTransientOrFormatError(ex))
        {
            return ApiResult<ReservationDto>.Fail("Unable to reach the parking API. Please try again.");
        }
    }

    public async Task<ApiResult> ReleaseReservationAsync(int reservationId, CancellationToken ct = default)
    {
        if (!session.IsAuthenticated)
        {
            return ApiResult.Fail("Please sign in to release your reservation.", 401);
        }

        try
        {
            using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/reservations/{reservationId}/release");
            using var response = await http.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                session.Clear();
                return ApiResult.Fail("Your session expired. Please sign in again.", 401);
            }

            if (response.IsSuccessStatusCode)
            {
                return ApiResult.Ok();
            }

            return ApiResult.Fail(
                await ReadProblemMessageAsync(response, "Could not release reservation.", ct),
                (int)response.StatusCode);
        }
        catch (Exception ex) when (IsTransientOrFormatError(ex))
        {
            return ApiResult.Fail("Unable to reach the parking API. Please try again.");
        }
    }

    private HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string relativeUri)
    {
        var request = new HttpRequestMessage(method, relativeUri);
        var token = session.Current?.AccessToken;
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    private static async Task<string> ReadProblemMessageAsync(
        HttpResponseMessage response,
        string fallback,
        CancellationToken ct)
    {
        try
        {
            var raw = await response.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("detail", out var detail) &&
                    detail.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(detail.GetString()))
                {
                    return detail.GetString()!;
                }

                if (doc.RootElement.TryGetProperty("title", out var title) &&
                    title.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(title.GetString()))
                {
                    return title.GetString()!;
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed response body and fall back to default error message.
        }

        return fallback;
    }

    private static bool IsTransientOrFormatError(Exception ex) =>
        ex is HttpRequestException or TaskCanceledException or NotSupportedException or JsonException;
}

public static class ApiClientServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IParkingApiClient"/> and scoped auth session state.</summary>
    public static IServiceCollection AddParkingApiClient(this IServiceCollection services, Uri baseAddress)
    {
        services.AddScoped<IAuthSession, AuthSession>();
        services.AddHttpClient<IParkingApiClient, ParkingApiClient>(c =>
        {
            c.BaseAddress = baseAddress;
            c.Timeout = TimeSpan.FromSeconds(10);
        });
        return services;
    }
}
