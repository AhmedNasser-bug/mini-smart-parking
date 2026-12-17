using SmartParking.Contracts;

namespace SmartParking.ApiClient;

public sealed record AuthUserSession(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string FullName,
    string Email,
    string Role);

/// <summary>Circuit/client-scoped authentication state shared across UI components.</summary>
public interface IAuthSession
{
    AuthUserSession? Current { get; }
    bool IsAuthenticated { get; }
    event Action? Changed;

    void SetSession(AuthResponse response, string email);
    void Restore(AuthUserSession session);
    void Clear();
}

internal sealed class AuthSession : IAuthSession
{
    public AuthUserSession? Current { get; private set; }

    public bool IsAuthenticated =>
        Current is not null &&
        !string.IsNullOrWhiteSpace(Current.AccessToken) &&
        Current.ExpiresAtUtc > DateTime.UtcNow;

    public event Action? Changed;

    public void SetSession(AuthResponse response, string email)
    {
        Current = new AuthUserSession(
            response.AccessToken,
            response.ExpiresAtUtc,
            response.FullName,
            email.Trim().ToLowerInvariant(),
            response.Role);
        Changed?.Invoke();
    }

    public void Restore(AuthUserSession session)
    {
        if (string.IsNullOrWhiteSpace(session.AccessToken) || session.ExpiresAtUtc <= DateTime.UtcNow)
        {
            Clear();
            return;
        }

        Current = session;
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (Current is null)
        {
            return;
        }

        Current = null;
        Changed?.Invoke();
    }
}
