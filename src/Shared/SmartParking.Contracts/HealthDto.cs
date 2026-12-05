namespace SmartParking.Contracts;

/// <summary>Health report returned by <c>GET /health</c>. Proves all three tiers are connected.</summary>
/// <param name="Api">Status of the API process itself ("Healthy").</param>
/// <param name="Database">Status of the PostgreSQL connection ("Healthy" or "Unhealthy").</param>
/// <param name="Version">Application version.</param>
/// <param name="CheckedAtUtc">When the check was performed.</param>
public sealed record HealthDto(string Api, string Database, string Version, DateTime CheckedAtUtc)
{
    public const string Healthy = "Healthy";
    public const string Unhealthy = "Unhealthy";

    public bool IsFullyHealthy => Api == Healthy && Database == Healthy;
}
