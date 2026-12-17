using Microsoft.Extensions.DependencyInjection;
using SmartParking.Business.Options;
using SmartParking.Business.Security;
using SmartParking.Business.Services;
using SmartParking.Data;

namespace SmartParking.Business;

public static class BusinessServiceCollectionExtensions
{
    /// <summary>
    /// Registers business services and, behind them, the data layer.
    /// The API calls only this method, so it never touches SmartParking.Data directly.
    /// </summary>
    public static IServiceCollection AddParkingBusiness(
        this IServiceCollection services,
        string connectionString,
        JwtOptions? jwtOptions = null)
    {
        services.AddParkingData(connectionString);
        services.AddSingleton(jwtOptions ?? new JwtOptions());
        services.AddSingleton<IPasswordHashService, Pbkdf2PasswordHashService>();
        services.AddScoped<ISystemStatusService, SystemStatusService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IParkingService, ParkingService>();
        return services;
    }

    /// <summary>Applies database migrations at startup (Development / Docker only).</summary>
    public static Task InitializeParkingDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
        => services.MigrateParkingDatabaseAsync(ct);
}
