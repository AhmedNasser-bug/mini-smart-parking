using SmartParking.Contracts;

namespace SmartParking.Data.Entities;

public sealed class ParkingSlot
{
    public int Id { get; set; }

    /// <summary>Human-readable code, e.g. "A1". Unique.</summary>
    public required string Code { get; set; }

    public required string Zone { get; set; }

    public SlotStatus Status { get; set; } = SlotStatus.Available;

    /// <summary>Optimistic concurrency token so two users can never reserve the same slot.</summary>
    public uint Version { get; set; }

    public List<Reservation> Reservations { get; set; } = [];
}
