namespace DataForStartups;

/// <summary>
/// Configuration options for <see cref="DataForStartupsClient"/>.
/// </summary>
public sealed class DataForStartupsOptions
{
    /// <summary>
    /// Default base URL for the DataForStartups REST API.
    /// </summary>
    public const string DefaultBaseUrl = "https://api.dataforstartups.io";

    /// <summary>
    /// Default maximum number of automatic retries for safe read requests.
    /// </summary>
    public const int DefaultMaxRetries = 2;

    /// <summary>
    /// Default maximum retry delay before failing fast.
    /// </summary>
    public static readonly TimeSpan DefaultMaxRetryDelay = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Environment variable names checked in priority order when <see cref="Token"/> and <see cref="ApiKey"/> are not provided.
    /// </summary>
    public static readonly IReadOnlyList<string> TokenEnvironmentVariables =
    [
        "DATAFORSTARTUPS_API_KEY",
        "DFS_TOKEN",
        "DATAFORSTARTUPS_TOKEN",
    ];

    /// <summary>
    /// Bearer token for authenticating API requests.
    /// When omitted, falls back to <see cref="ApiKey"/>, then environment variables
    /// <c>DATAFORSTARTUPS_API_KEY</c>, <c>DFS_TOKEN</c>, and <c>DATAFORSTARTUPS_TOKEN</c>.
    /// </summary>
    public string? Token { get; set; }

    /// <summary>
    /// Alias for <see cref="Token"/>. Used when <see cref="Token"/> is not set.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Base URL for the DataForStartups API. Defaults to <see cref="DefaultBaseUrl"/>.
    /// </summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>
    /// Optional <see cref="System.Net.Http.HttpClient"/> instance managed by the caller.
    /// When provided, the client will not dispose it.
    /// </summary>
    public HttpClient? HttpClient { get; set; }

    /// <summary>
    /// Maximum number of retries for safe read requests (<c>GET</c> and <c>POST /query</c>) on
    /// HTTP 429, 502, 503, and 504. Defaults to 2.
    /// </summary>
    public int MaxRetries { get; set; } = DefaultMaxRetries;

    /// <summary>
    /// Maximum delay allowed when honoring <c>Retry-After</c> or exponential backoff.
    /// If a <c>Retry-After</c> header exceeds this value, the client fails fast without sleeping.
    /// Defaults to 10 seconds.
    /// </summary>
    public TimeSpan MaxRetryDelay { get; set; } = DefaultMaxRetryDelay;

    /// <summary>
    /// Optional asynchronous delay delegate used between retry attempts. Defaults to <see cref="Task.Delay(TimeSpan, CancellationToken)"/>.
    /// </summary>
    public Func<TimeSpan, CancellationToken, Task>? DelayAsync { get; set; }

    /// <summary>
    /// Optional UTC clock delegate used when evaluating HTTP-date <c>Retry-After</c> headers.
    /// Defaults to <see cref="DateTimeOffset.UtcNow"/>.
    /// </summary>
    public Func<DateTimeOffset>? UtcNow { get; set; }

    internal string? ResolveToken()
    {
        if (!string.IsNullOrWhiteSpace(Token))
        {
            return Token.Trim();
        }

        if (!string.IsNullOrWhiteSpace(ApiKey))
        {
            return ApiKey.Trim();
        }

        foreach (var envVar in TokenEnvironmentVariables)
        {
            var value = Environment.GetEnvironmentVariable(envVar);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }
}
