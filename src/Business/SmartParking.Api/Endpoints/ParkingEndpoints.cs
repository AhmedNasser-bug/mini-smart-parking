using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SmartParking.Api.Infrastructure;
using SmartParking.Business.Services;
using SmartParking.Contracts;

namespace SmartParking.Api.Endpoints;

public static class ParkingEndpoints
{
    public static IEndpointRouteBuilder MapParkingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/slots", async (string? zone, IParkingService parking, CancellationToken ct) =>
                TypedResults.Ok(await parking.GetSlotsAsync(zone, ct)))
            .WithTags("Slots")
            .WithName("GetParkingSlots")
            .WithSummary("List all parking slots with optional zone filtering.")
            .Produces<IReadOnlyList<SlotDto>>();

        var reservations = app.MapGroup("/api/reservations")
            .WithTags("Reservations")
            .RequireAuthorization();

        reservations.MapGet("/active", async Task<Results<Ok<ReservationDto>, NoContent>> (
                ClaimsPrincipal user,
                IParkingService parking,
                CancellationToken ct) =>
            {
                var active = await parking.GetActiveReservationAsync(user.GetUserId(), ct);
                return active is null ? TypedResults.NoContent() : TypedResults.Ok(active);
            })
            .WithName("GetActiveReservation")
            .WithSummary("Get the authenticated user's active reservation, if any.")
            .Produces<ReservationDto>()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        reservations.MapPost("/", async (
                ReserveSlotRequest request,
                ClaimsPrincipal user,
                IParkingService parking,
                CancellationToken ct) =>
            {
                var created = await parking.ReserveAsync(user.GetUserId(), request.SlotId, ct);
                return TypedResults.Created($"/api/reservations/{created.Id}", created);
            })
            .WithName("ReserveSlot")
            .WithSummary("Reserve an available parking slot atomically.")
            .Produces<ReservationDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        reservations.MapPost("/{id:int}/release", async (
                int id,
                ClaimsPrincipal user,
                IParkingService parking,
                CancellationToken ct) =>
            {
                await parking.ReleaseAsync(user.GetUserId(), id, user.IsAdmin(), ct);
                return TypedResults.NoContent();
            })
            .WithName("ReleaseReservation")
            .WithSummary("Release an active parking reservation.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
