namespace SmartParking.Data.Entities;

public sealed class User
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public string Role { get; set; } = Roles.Driver;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<Reservation> Reservations { get; set; } = [];
}

public static class Roles
{
    public const string Driver = "Driver";
    public const string Admin = "Admin";
}
