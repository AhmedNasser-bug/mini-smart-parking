using Microsoft.EntityFrameworkCore;
using SmartParking.Contracts;
using SmartParking.Data.Entities;

namespace SmartParking.Data;

public sealed class ParkingDbContext(DbContextOptions<ParkingDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ParkingSlot> ParkingSlots => Set<ParkingSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            e.Property(u => u.Email).HasMaxLength(200).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.PasswordHash).IsRequired();
            e.Property(u => u.Role).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<ParkingSlot>(e =>
        {
            e.ToTable("parking_slots");
            e.Property(s => s.Code).HasMaxLength(10).IsRequired();
            e.HasIndex(s => s.Code).IsUnique();
            e.Property(s => s.Zone).HasMaxLength(20).IsRequired();
            e.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            // PostgreSQL system column xmin acts as the optimistic concurrency token.
            if (Database.IsNpgsql())
            {
                e.Property(s => s.Version).IsRowVersion();
            }
            else
            {
                e.Property(s => s.Version).IsConcurrencyToken();
            }
            e.HasData(SeedSlots());
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            e.ToTable("reservations");
            e.Ignore(r => r.IsActive);
            e.HasOne(r => r.User).WithMany(u => u.Reservations).HasForeignKey(r => r.UserId);
            e.HasOne(r => r.Slot).WithMany(s => s.Reservations).HasForeignKey(r => r.SlotId);
            // Business rule backed by the database: a slot can have only one active reservation.
            e.HasIndex(r => r.SlotId).IsUnique().HasFilter("\"ReleasedAtUtc\" IS NULL");
            // Business rule backed by the database: a user can have only one active reservation.
            e.HasIndex(r => r.UserId).IsUnique().HasFilter("\"ReleasedAtUtc\" IS NULL");
        });
    }

    /// <summary>12 demo slots: zone A (A1..A6) and zone B (B1..B6).</summary>
    private static IEnumerable<ParkingSlot> SeedSlots()
    {
        var id = 1;
        foreach (var zone in new[] { "A", "B" })
        {
            for (var n = 1; n <= 6; n++)
            {
                yield return new ParkingSlot { Id = id++, Code = $"{zone}{n}", Zone = $"Zone {zone}", Status = SlotStatus.Available };
            }
        }
    }
}
