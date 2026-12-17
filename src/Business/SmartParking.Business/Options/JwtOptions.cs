namespace SmartParking.Business.Options;

public sealed class JwtOptions
{
    public const string SectionName = "JWT";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "SmartParking.Api";
    public string Audience { get; set; } = "SmartParking.Clients";
    public int ExpiryMinutes { get; set; } = 120;
}
