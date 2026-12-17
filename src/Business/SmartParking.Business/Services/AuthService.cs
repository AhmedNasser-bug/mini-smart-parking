using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartParking.Business.Exceptions;
using SmartParking.Business.Options;
using SmartParking.Business.Security;
using SmartParking.Contracts;
using SmartParking.Data;
using SmartParking.Data.Entities;

namespace SmartParking.Business.Services;

public sealed class AuthService(
    ParkingDbContext db,
    IPasswordHashService passwordHashService,
    JwtOptions jwtOptions) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length is < 2 or > 100)
        {
            throw new ValidationException("Full name must be between 2 and 100 characters.");
        }

        var email = NormalizeEmail(request.Email);
        if (!IsValidEmail(email))
        {
            throw new ValidationException("Please provide a valid email address.");
        }

        var password = request.Password ?? string.Empty;
        if (password.Length is < 8 or > 128)
        {
            throw new ValidationException("Password must be between 8 and 128 characters.");
        }

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = passwordHashService.Hash(password),
            Role = Roles.Driver,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        return IssueToken(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = NormalizeEmail(request.Email);
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            throw new ValidationException("Email and password are required.");
        }

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !passwordHashService.Verify(password, user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        return IssueToken(user);
    }

    public async Task<UserProfileDto?> GetProfileAsync(int userId, CancellationToken ct = default)
    {
        return await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserProfileDto(u.Id, u.FullName, u.Email, u.Role))
            .SingleOrDefaultAsync(ct);
    }

    private AuthResponse IssueToken(User user)
    {
        var keyBytes = Encoding.UTF8.GetBytes(jwtOptions.Key ?? string.Empty);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("JWT:Key must be at least 32 bytes.");
        }

        var now = DateTime.UtcNow;
        var expiryMinutes = jwtOptions.ExpiryMinutes > 0 ? jwtOptions.ExpiryMinutes : 120;
        var expiresAtUtc = now.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var credentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtOptions.Issuer,
            audience: jwtOptions.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        return new AuthResponse(accessToken, expiresAtUtc, user.FullName, user.Role);
    }

    private static string NormalizeEmail(string? email) =>
        email?.Trim().ToLowerInvariant() ?? string.Empty;

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > 200 || email.Contains(' '))
        {
            return false;
        }

        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@'))
        {
            return false;
        }

        var dot = email.IndexOf('.', at + 1);
        return dot > at + 1 && dot < email.Length - 1;
    }
}
