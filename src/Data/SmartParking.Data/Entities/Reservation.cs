namespace SmartParking.Data.Entities;

public sealed class Reservation
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int SlotId { get; set; }
    public ParkingSlot? Slot { get; set; }

    public DateTime ReservedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Null while the reservation is active.</summary>
    public DateTime? ReleasedAtUtc { get; set; }

    public bool IsActive => ReleasedAtUtc is null;
}
