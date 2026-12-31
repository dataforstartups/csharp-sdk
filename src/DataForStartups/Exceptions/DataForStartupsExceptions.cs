using System.Text.RegularExpressions;

namespace DataForStartups;

/// <summary>
/// Base exception thrown when the DataForStartups API returns an error response.
/// Never includes the <c>Authorization</c> header or Bearer token in messages or properties.
/// </summary>
public class DataForStartupsException : Exception
{
    /// <summary>
    /// HTTP status code returned by the API.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Machine-readable error code returned by the API (e.g. <c>unauthorized</c>, <c>invalid_filter</c>).
    /// New codes can be added at any time.
    /// </summary>
    public string? ErrorCode { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="DataForStartupsException"/>.
    /// </summary>
    public DataForStartupsException(
        string message,
        int statusCode,
        string? errorCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}

/// <summary>
/// Thrown when the API rejects authentication or authorization (HTTP 401 or 403).
/// </summary>
public sealed class AuthenticationException : DataForStartupsException
{
    /// <summary>
    /// Initializes a new instance of <see cref="AuthenticationException"/>.
    /// </summary>
    public AuthenticationException(
        string message,
        int statusCode = 401,
        string? errorCode = null,
        Exception? innerException = null)
        : base(message, statusCode, errorCode, innerException)
    {
    }
}

/// <summary>
/// Thrown on HTTP 402. <see cref="DataForStartupsException.ErrorCode"/> says why:
/// <c>payment_required</c> when the plan does not include it,
/// <c>row_limit_reached</c> when the rows of the month are used up or a file needs more than are left.
/// </summary>
public sealed class PaymentRequiredException : DataForStartupsException
{
    /// <summary>
    /// Optional checkout URL returned by the API to upgrade the account plan.
    /// </summary>
    public string? CheckoutUrl { get; }

    /// <summary>
    /// When you get new rows, as an ISO-8601 timestamp. Null unless the code is <c>row_limit_reached</c>.
    /// </summary>
    public string? ResetsAt { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="PaymentRequiredException"/>.
    /// </summary>
    public PaymentRequiredException(
        string message,
        string? checkoutUrl = null,
        string? errorCode = "payment_required",
        Exception? innerException = null,
        string? resetsAt = null)
        : base(message, 402, errorCode, innerException)
    {
        CheckoutUrl = checkoutUrl;
        ResetsAt = resetsAt;
    }
}

/// <summary>
/// Thrown when the API rate limit is exceeded (HTTP 429).
/// </summary>
public sealed class RateLimitException : DataForStartupsException
{
    /// <summary>
    /// Parsed <c>Retry-After</c> duration in seconds, if provided by the server.
    /// </summary>
    public double? RetryAfterSeconds { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="RateLimitException"/>.
    /// </summary>
    public RateLimitException(
        string message,
        double? retryAfterSeconds = null,
        string? errorCode = "rate_limited",
        Exception? innerException = null)
        : base(message, 429, errorCode, innerException)
    {
        RetryAfterSeconds = retryAfterSeconds;
    }
}

/// <summary>
/// Thrown when the requested dataset or export is not found (HTTP 404).
/// </summary>
public sealed class NotFoundException : DataForStartupsException
{
    /// <summary>
    /// Initializes a new instance of <see cref="NotFoundException"/>.
    /// </summary>
    public NotFoundException(
        string message,
        string? errorCode = "not_found",
        Exception? innerException = null)
        : base(message, 404, errorCode, innerException)
    {
    }
}

/// <summary>
/// Thrown when the API rejects request parameters, filters, or sort options (HTTP 400).
/// </summary>
public sealed class InvalidRequestException : DataForStartupsException
{
    /// <summary>
    /// Initializes a new instance of <see cref="InvalidRequestException"/>.
    /// </summary>
    public InvalidRequestException(
        string message,
        string? errorCode = "invalid_request",
        Exception? innerException = null)
        : base(message, 400, errorCode, innerException)
    {
    }
}

internal static partial class TokenSanitizer
{
    [GeneratedRegex(@"Authorization\s*:\s*Bearer\s+\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AuthorizationHeaderRegex();

    [GeneratedRegex(@"\bBearer\s+[A-Za-z0-9._\-~+/]+=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BearerTokenRegex();

    public static string Sanitize(string? value, string? token)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var sanitized = value;

        if (!string.IsNullOrEmpty(token))
        {
            sanitized = sanitized.Replace(token, "[REDACTED]", StringComparison.Ordinal);
        }

        sanitized = AuthorizationHeaderRegex().Replace(sanitized, "Authorization: [REDACTED]");
        sanitized = BearerTokenRegex().Replace(sanitized, "Bearer [REDACTED]");
        return sanitized;
    }

    public static string? SanitizeNullable(string? value, string? token)
    {
        return value is null ? null : Sanitize(value, token);
    }
}
