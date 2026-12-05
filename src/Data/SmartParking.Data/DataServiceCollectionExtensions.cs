using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SmartParking.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>Registers the EF Core context for PostgreSQL. Called only by the Business layer.</summary>
    public static IServiceCollection AddParkingData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ParkingDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }

    /// <summary>Applies pending EF Core migrations (creates tables + seed slots).</summary>
    public static async Task MigrateParkingDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
        await db.Database.MigrateAsync(ct);
    }
}
