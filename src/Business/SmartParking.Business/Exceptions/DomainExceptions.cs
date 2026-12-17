namespace SmartParking.Business.Exceptions;

public abstract class DomainException(string message, int statusCode, string title) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

public sealed class ValidationException(string message)
    : DomainException(message, 400, "Validation failed");

public sealed class UnauthorizedException(string message)
    : DomainException(message, 401, "Unauthorized");

public sealed class ForbiddenException(string message)
    : DomainException(message, 403, "Forbidden");

public sealed class NotFoundException(string message)
    : DomainException(message, 404, "Resource not found");

public sealed class ConflictException(string message)
    : DomainException(message, 409, "Conflict");
