using Microsoft.EntityFrameworkCore;
using SmartParking.Business.Exceptions;
using SmartParking.Contracts;
using SmartParking.Data;
using SmartParking.Data.Entities;

namespace SmartParking.Business.Services;

public sealed class ParkingService(ParkingDbContext db) : IParkingService
{
    public async Task<IReadOnlyList<SlotDto>> GetSlotsAsync(string? zone = null, CancellationToken ct = default)
    {
        IQueryable<ParkingSlot> query = db.ParkingSlots.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(zone))
        {
            var normalizedLower = zone.Trim().ToLowerInvariant();
            var prefixedLower = normalizedLower.StartsWith("zone ", StringComparison.Ordinal)
                ? normalizedLower
                : $"zone {normalizedLower}";

            query = query.Where(s => s.Zone.ToLower() == normalizedLower || s.Zone.ToLower() == prefixedLower);
        }

        return await query
            .OrderBy(s => s.Zone)
            .ThenBy(s => s.Id)
            .Select(s => new SlotDto(s.Id, s.Code, s.Zone, s.Status))
            .ToListAsync(ct);
    }

    public async Task<ReservationDto?> GetActiveReservationAsync(int userId, CancellationToken ct = default)
    {
        return await db.Reservations
            .AsNoTracking()
            .Where(r => r.UserId == userId && r.ReleasedAtUtc == null)
            .OrderByDescending(r => r.ReservedAtUtc)
            .Select(r => new ReservationDto(r.Id, r.SlotId, r.Slot!.Code, r.ReservedAtUtc, r.ReleasedAtUtc))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ReservationDto> ReserveAsync(int userId, int slotId, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var userExists = await db.Users.AnyAsync(u => u.Id == userId, ct);
        if (!userExists)
        {
            throw new UnauthorizedException("User account no longer exists. Please sign in again.");
        }

        var hasActiveReservation = await db.Reservations
            .AnyAsync(r => r.UserId == userId && r.ReleasedAtUtc == null, ct);

        if (hasActiveReservation)
        {
            throw new ConflictException("You already hold an active parking reservation. Release it before reserving another slot.");
        }

        var slot = await db.ParkingSlots.SingleOrDefaultAsync(s => s.Id == slotId, ct)
            ?? throw new NotFoundException($"Parking slot {slotId} was not found.");

        if (slot.Status != SlotStatus.Available)
        {
            throw new ConflictException($"Parking slot {slot.Code} is currently occupied.");
        }

        slot.Status = SlotStatus.Occupied;
        if (!db.Database.IsNpgsql())
        {
            slot.Version++;
        }

        var reservation = new Reservation
        {
            UserId = userId,
            SlotId = slot.Id,
            ReservedAtUtc = DateTime.UtcNow
        };

        db.Reservations.Add(reservation);

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException($"Parking slot {slot.Code} was just reserved by another driver.");
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Could not complete reservation because either the slot is occupied or you already hold an active reservation.");
        }

        return new ReservationDto(reservation.Id, slot.Id, slot.Code, reservation.ReservedAtUtc, reservation.ReleasedAtUtc);
    }

    public async Task ReleaseAsync(int userId, int reservationId, bool isAdmin = false, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var reservation = await db.Reservations
            .Include(r => r.Slot)
            .SingleOrDefaultAsync(r => r.Id == reservationId, ct)
            ?? throw new NotFoundException($"Reservation {reservationId} was not found.");

        if (reservation.UserId != userId && !isAdmin)
        {
            throw new ForbiddenException("You may only release your own active reservation.");
        }

        if (reservation.ReleasedAtUtc is not null)
        {
            throw new ConflictException("This reservation has already been released.");
        }

        reservation.ReleasedAtUtc = DateTime.UtcNow;

        if (reservation.Slot is not null)
        {
            reservation.Slot.Status = SlotStatus.Available;
            if (!db.Database.IsNpgsql())
            {
                reservation.Slot.Version++;
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Reservation state changed concurrently. Please refresh and try again.");
        }
    }
}
