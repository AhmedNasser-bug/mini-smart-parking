namespace SmartParking.ApiClient;

public sealed record ApiResult(bool Succeeded, string? ErrorMessage = null, int? StatusCode = null)
{
    public static ApiResult Ok() => new(true);
    public static ApiResult Fail(string errorMessage, int? statusCode = null) => new(false, errorMessage, statusCode);
}

public sealed record ApiResult<T>(bool Succeeded, T? Data = default, string? ErrorMessage = null, int? StatusCode = null)
{
    public static ApiResult<T> Ok(T data) => new(true, data);
    public static ApiResult<T> Fail(string errorMessage, int? statusCode = null) => new(false, default, errorMessage, statusCode);
}
