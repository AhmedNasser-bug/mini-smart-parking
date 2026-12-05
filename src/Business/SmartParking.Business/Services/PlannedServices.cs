using SmartParking.Contracts;

namespace SmartParking.Business.Services;

/// <summary>
/// Slot browsing, reserving and releasing. Implemented in Phases 2-3.
/// Canonical rules live in AGENTS.md ("Business rules").
/// </summary>
public interface IParkingService
{
    Task<IReadOnlyList<SlotDto>> GetSlotsAsync(CancellationToken ct = default);
    Task<ReservationDto> ReserveAsync(int userId, int slotId, CancellationToken ct = default);
    Task ReleaseAsync(int userId, int reservationId, CancellationToken ct = default);
    Task<ReservationDto?> GetActiveReservationAsync(int userId, CancellationToken ct = default);
}

/// <summary>Registration and login. Implemented in Phase 1.</summary>
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}
