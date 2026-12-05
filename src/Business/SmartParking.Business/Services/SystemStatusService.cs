using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartParking.Contracts;
using SmartParking.Data;

namespace SmartParking.Business.Services;

public interface ISystemStatusService
{
    /// <summary>Checks every tier the API depends on (currently: the database).</summary>
    Task<HealthDto> GetHealthAsync(CancellationToken ct = default);
}

public sealed class SystemStatusService(ParkingDbContext db, ILogger<SystemStatusService> logger) : ISystemStatusService
{
    private static readonly string AppVersion =
        typeof(SystemStatusService).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public async Task<HealthDto> GetHealthAsync(CancellationToken ct = default)
    {
        var database = HealthDto.Unhealthy;
        try
        {
            if (await db.Database.CanConnectAsync(ct))
            {
                database = HealthDto.Healthy;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Database health check failed");
        }

        return new HealthDto(HealthDto.Healthy, database, AppVersion, DateTime.UtcNow);
    }
}
