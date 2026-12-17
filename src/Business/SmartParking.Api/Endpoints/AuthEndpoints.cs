using System.Security.Claims;
using SmartParking.Api.Infrastructure;
using SmartParking.Business.Services;
using SmartParking.Contracts;

namespace SmartParking.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", async (RegisterRequest request, IAuthService auth, CancellationToken ct) =>
            {
                var response = await auth.RegisterAsync(request, ct);
                return TypedResults.Created("/api/auth/me", response);
            })
            .WithName("RegisterDriver")
            .WithSummary("Register a new driver account and return a JWT access token.")
            .Produces<AuthResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", async (LoginRequest request, IAuthService auth, CancellationToken ct) =>
                TypedResults.Ok(await auth.LoginAsync(request, ct)))
            .WithName("Login")
            .WithSummary("Authenticate with email and password to receive a JWT access token.")
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/me", async (ClaimsPrincipal user, IAuthService auth, CancellationToken ct) =>
            {
                var profile = await auth.GetProfileAsync(user.GetUserId(), ct);
                return profile is null ? Results.NotFound() : TypedResults.Ok(profile);
            })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithSummary("Return the authenticated driver's profile.")
            .Produces<UserProfileDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
