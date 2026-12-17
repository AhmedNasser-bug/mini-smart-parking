namespace SmartParking.Contracts;

/// <summary>Status values shared by the API and every client.</summary>
public enum SlotStatus
{
    Available = 0,
    Occupied = 1
}

/// <summary>A parking slot as seen by clients.</summary>
public sealed record SlotDto(int Id, string Code, string Zone, SlotStatus Status);

/// <summary>A reservation as seen by clients.</summary>
public sealed record ReservationDto(int Id, int SlotId, string SlotCode, DateTime ReservedAtUtc, DateTime? ReleasedAtUtc);

/// <summary>Registration request (Phase 1).</summary>
public sealed record RegisterRequest(string FullName, string Email, string Password);

/// <summary>Login request (Phase 1).</summary>
public sealed record LoginRequest(string Email, string Password);

/// <summary>JWT returned after a successful login (Phase 1).</summary>
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, string FullName, string Role);

/// <summary>Request to reserve a specific parking slot (Phase 3).</summary>
public sealed record ReserveSlotRequest(int SlotId);

/// <summary>Authenticated user profile returned by GET /api/auth/me.</summary>
public sealed record UserProfileDto(int Id, string FullName, string Email, string Role);
