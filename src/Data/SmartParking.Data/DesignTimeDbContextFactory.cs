using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SmartParking.Data;

/// <summary>
/// Lets <c>dotnet ef migrations add</c> run against this project alone, without starting the API.
/// The connection string is only used at design time.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ParkingDbContext>
{
    public ParkingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Parking")
            ?? "Host=localhost;Port=5432;Database=smartparking;Username=parking;Password=change-me-please";

        var options = new DbContextOptionsBuilder<ParkingDbContext>().UseNpgsql(connectionString).Options;
        return new ParkingDbContext(options);
    }
}
