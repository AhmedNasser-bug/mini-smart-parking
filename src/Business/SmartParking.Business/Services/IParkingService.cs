using SmartParking.Contracts;

namespace SmartParking.Business.Services;

/// <summary>
/// Slot browsing, reserving, and releasing (Phases 2-3).
/// Canonical business rules live in AGENTS.md.
/// </summary>
public interface IParkingService
{
    Task<IReadOnlyList<SlotDto>> GetSlotsAsync(string? zone = null, CancellationToken ct = default);
    Task<ReservationDto> ReserveAsync(int userId, int slotId, CancellationToken ct = default);
    Task ReleaseAsync(int userId, int reservationId, bool isAdmin = false, CancellationToken ct = default);
    Task<ReservationDto?> GetActiveReservationAsync(int userId, CancellationToken ct = default);
}
