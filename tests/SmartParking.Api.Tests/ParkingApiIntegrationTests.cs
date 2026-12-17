using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartParking.Contracts;
using SmartParking.Data;

namespace SmartParking.Api.Tests;

public sealed class ParkingApiIntegrationTests
{
    private sealed class SqliteApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Parking", "DataSource=:memory:");
            builder.UseSetting("Database:AutoMigrate", "false");
            builder.UseSetting("JWT:Key", "integration-test-signing-key-32bytes-minimum!");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ParkingDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ParkingDbContext>>();
                services.RemoveAll<ParkingDbContext>();
                services.AddDbContext<ParkingDbContext>(options => options.UseSqlite(_connection));
            });
        }

        public async Task InitializeAsync()
        {
            await _connection.OpenAsync();
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        public new async Task DisposeAsync()
        {
            await base.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task Register_returns_201_and_allows_authenticated_me_profile()
    {
        await using var factory = new SqliteApiFactory();
        await factory.InitializeAsync();
        var client = factory.CreateClient();

        var regResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ahmed Nasser", "ahmed@smartparking.dev", "StrongPass123"));

        Assert.Equal(HttpStatusCode.Created, regResponse.StatusCode);
        var auth = await regResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.Equal("Ahmed Nasser", auth.FullName);
        Assert.Equal("Driver", auth.Role);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var meResponse = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);

        var profile = await meResponse.Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.NotNull(profile);
        Assert.Equal("ahmed@smartparking.dev", profile.Email);
    }

    [Fact]
    public async Task Register_rejects_duplicate_email_with_409_and_invalid_input_with_400()
    {
        await using var factory = new SqliteApiFactory();
        await factory.InitializeAsync();
        var client = factory.CreateClient();

        var badEmailResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ahmed", "not-an-email", "StrongPass123"));
        Assert.Equal(HttpStatusCode.BadRequest, badEmailResponse.StatusCode);

        var weakPasswordResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ahmed", "ahmed@smartparking.dev", "short"));
        Assert.Equal(HttpStatusCode.BadRequest, weakPasswordResponse.StatusCode);

        var first = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ahmed Nasser", "ahmed@smartparking.dev", "StrongPass123"));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ahmed Duplicate", "AHMED@smartparking.dev", "StrongPass123"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Login_returns_200_for_valid_credentials_and_401_for_invalid_password()
    {
        await using var factory = new SqliteApiFactory();
        await factory.InitializeAsync();
        var client = factory.CreateClient();

        await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Sara Ali", "sara@smartparking.dev", "SecretPass123"));

        var invalid = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("sara@smartparking.dev", "WrongPassword123"));
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);

        var valid = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("sara@smartparking.dev", "SecretPass123"));
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);

        var auth = await valid.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Equal("Sara Ali", auth.FullName);
    }

    [Fact]
    public async Task Slots_endpoint_returns_12_seeded_slots_and_filters_by_zone()
    {
        await using var factory = new SqliteApiFactory();
        await factory.InitializeAsync();
        var client = factory.CreateClient();

        var allSlots = await client.GetFromJsonAsync<List<SlotDto>>("/api/slots");
        Assert.NotNull(allSlots);
        Assert.Equal(12, allSlots.Count);
        Assert.All(allSlots, s => Assert.Equal(SlotStatus.Available, s.Status));

        var zoneASlots = await client.GetFromJsonAsync<List<SlotDto>>("/api/slots?zone=Zone+A");
        Assert.NotNull(zoneASlots);
        Assert.Equal(6, zoneASlots.Count);
        Assert.All(zoneASlots, s => Assert.Equal("Zone A", s.Zone));
    }

    [Fact]
    public async Task Protected_reservation_endpoints_require_authentication()
    {
        await using var factory = new SqliteApiFactory();
        await factory.InitializeAsync();
        var client = factory.CreateClient();

        var activeResponse = await client.GetAsync("/api/reservations/active");
        Assert.Equal(HttpStatusCode.Unauthorized, activeResponse.StatusCode);

        var reserveResponse = await client.PostAsJsonAsync("/api/reservations", new ReserveSlotRequest(1));
        Assert.Equal(HttpStatusCode.Unauthorized, reserveResponse.StatusCode);
    }

    [Fact]
    public async Task Reserve_and_release_lifecycle_updates_slot_status_and_active_reservation()
    {
        await using var factory = new SqliteApiFactory();
        await factory.InitializeAsync();
        var client = factory.CreateClient();

        var token = await RegisterAndGetTokenAsync(client, "Omar Khaled", "omar@smartparking.dev");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var reserveResp = await client.PostAsJsonAsync("/api/reservations", new ReserveSlotRequest(1));
        Assert.Equal(HttpStatusCode.Created, reserveResp.StatusCode);
        var reservation = await reserveResp.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(reservation);
        Assert.Equal(1, reservation.SlotId);
        Assert.Equal("A1", reservation.SlotCode);
        Assert.Null(reservation.ReleasedAtUtc);

        var slotsAfterReserve = await client.GetFromJsonAsync<List<SlotDto>>("/api/slots");
        Assert.Equal(SlotStatus.Occupied, slotsAfterReserve!.Single(s => s.Id == 1).Status);

        var activeResp = await client.GetAsync("/api/reservations/active");
        Assert.Equal(HttpStatusCode.OK, activeResp.StatusCode);
        var active = await activeResp.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.Equal(reservation.Id, active!.Id);

        var releaseResp = await client.PostAsync($"/api/reservations/{reservation.Id}/release", null);
        Assert.Equal(HttpStatusCode.NoContent, releaseResp.StatusCode);

        var slotsAfterRelease = await client.GetFromJsonAsync<List<SlotDto>>("/api/slots");
        Assert.Equal(SlotStatus.Available, slotsAfterRelease!.Single(s => s.Id == 1).Status);

        var activeAfterRelease = await client.GetAsync("/api/reservations/active");
        Assert.Equal(HttpStatusCode.NoContent, activeAfterRelease.StatusCode);
    }

    [Fact]
    public async Task Canonical_rules_enforce_single_active_reservation_slot_conflict_ownership_and_double_release()
    {
        await using var factory = new SqliteApiFactory();
        await factory.InitializeAsync();

        var user1Client = factory.CreateClient();
        var user1Token = await RegisterAndGetTokenAsync(user1Client, "Driver One", "driver1@smartparking.dev");
        user1Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user1Token);

        var user2Client = factory.CreateClient();
        var user2Token = await RegisterAndGetTokenAsync(user2Client, "Driver Two", "driver2@smartparking.dev");
        user2Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user2Token);

        // User 1 reserves slot 1.
        var firstReserve = await user1Client.PostAsJsonAsync("/api/reservations", new ReserveSlotRequest(1));
        Assert.Equal(HttpStatusCode.Created, firstReserve.StatusCode);
        var reservation = await firstReserve.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(reservation);

        // Rule 3: User 1 cannot hold a second simultaneous active reservation -> 409.
        var secondSlotAttempt = await user1Client.PostAsJsonAsync("/api/reservations", new ReserveSlotRequest(2));
        Assert.Equal(HttpStatusCode.Conflict, secondSlotAttempt.StatusCode);

        // Rule 2: User 2 cannot reserve already-occupied slot 1 -> 409.
        var occupiedSlotAttempt = await user2Client.PostAsJsonAsync("/api/reservations", new ReserveSlotRequest(1));
        Assert.Equal(HttpStatusCode.Conflict, occupiedSlotAttempt.StatusCode);

        // Rule 4: Non-admin User 2 cannot release User 1's reservation -> 403.
        var forbiddenRelease = await user2Client.PostAsync($"/api/reservations/{reservation.Id}/release", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRelease.StatusCode);

        // User 1 releases their reservation -> 204.
        var validRelease = await user1Client.PostAsync($"/api/reservations/{reservation.Id}/release", null);
        Assert.Equal(HttpStatusCode.NoContent, validRelease.StatusCode);

        // Releasing an already-released reservation -> 409.
        var doubleRelease = await user1Client.PostAsync($"/api/reservations/{reservation.Id}/release", null);
        Assert.Equal(HttpStatusCode.Conflict, doubleRelease.StatusCode);
    }

    private static async Task<string> RegisterAndGetTokenAsync(HttpClient client, string fullName, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(fullName, email, "StrongPass123"));
        resp.EnsureSuccessStatusCode();
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.AccessToken;
    }
}
