using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace DataForStartups;

/// <summary>
/// Async client for the DataForStartups REST API.
/// </summary>
public sealed class DataForStartupsClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly ProductInfoHeaderValue UserAgentHeader =
        new("DataForStartups.NET", "0.2.0");

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly Uri _baseUri;
    private readonly string? _token;
    private readonly int _maxRetries;
    private readonly TimeSpan _maxRetryDelay;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private readonly Func<DateTimeOffset> _utcNow;
    private bool _disposed;

    /// <summary>
    /// Initializes a new <see cref="DataForStartupsClient"/> with optional configuration.
    /// </summary>
    public DataForStartupsClient(DataForStartupsOptions? options = null)
    {
        options ??= new DataForStartupsOptions();

        if (options.MaxRetries < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxRetries must be zero or greater.");
        }

        if (options.MaxRetryDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxRetryDelay must be zero or greater.");
        }

        var rawBaseUrl = string.IsNullOrWhiteSpace(options.BaseUrl)
            ? DataForStartupsOptions.DefaultBaseUrl
            : options.BaseUrl.Trim().TrimEnd('/');

        if (!Uri.TryCreate(rawBaseUrl + "/", UriKind.Absolute, out var parsedBaseUri)
            || (parsedBaseUri.Scheme != Uri.UriSchemeHttp && parsedBaseUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("BaseUrl must be an absolute HTTP or HTTPS URI.", nameof(options));
        }

        _baseUri = parsedBaseUri;
        _token = options.ResolveToken();
        _maxRetries = options.MaxRetries;
        _maxRetryDelay = options.MaxRetryDelay;
        _delayAsync = options.DelayAsync ?? ((delay, ct) => Task.Delay(delay, ct));
        _utcNow = options.UtcNow ?? (() => DateTimeOffset.UtcNow);

        if (options.HttpClient is not null)
        {
            _httpClient = options.HttpClient;
            _ownsHttpClient = false;
        }
        else
        {
            _httpClient = new HttpClient();
            _ownsHttpClient = true;
        }
    }

    /// <summary>
    /// Initializes a new <see cref="DataForStartupsClient"/> with the specified Bearer token.
    /// </summary>
    public DataForStartupsClient(string token)
        : this(new DataForStartupsOptions { Token = token })
    {
    }

    /// <summary>
    /// Lists all available datasets (<c>GET /v1/datasets</c>).
    /// </summary>
    public async Task<IReadOnlyList<DatasetSummary>> ListDatasetsAsync(CancellationToken cancellationToken = default)
    {
        var envelope = await SendJsonAsync<DatasetsListEnvelope>(
            HttpMethod.Get,
            "v1/datasets",
            body: null,
            includeAuth: true,
            allowRetry: true,
            cancellationToken).ConfigureAwait(false);

        return envelope.Datasets ?? [];
    }

    /// <summary>
    /// Describes the schema and allowed enum values for a single dataset (<c>GET /v1/datasets/{dataset}</c>).
    /// </summary>
    public Task<DatasetDescription> DescribeDatasetAsync(
        string dataset,
        CancellationToken cancellationToken = default)
    {
        ValidatePathSegment(dataset, nameof(dataset));

        return SendJsonAsync<DatasetDescription>(
            HttpMethod.Get,
            $"v1/datasets/{Uri.EscapeDataString(dataset)}",
            body: null,
            includeAuth: true,
            allowRetry: true,
            cancellationToken);
    }

    /// <summary>
    /// Queries a single page of rows from a dataset (<c>POST /v1/datasets/{dataset}/query</c>).
    /// </summary>
    public Task<QueryResponse> QueryDatasetAsync(
        string dataset,
        QueryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ValidatePathSegment(dataset, nameof(dataset));

        return SendJsonAsync<QueryResponse>(
            HttpMethod.Post,
            $"v1/datasets/{Uri.EscapeDataString(dataset)}/query",
            body: options ?? new QueryOptions(),
            includeAuth: true,
            allowRetry: true,
            cancellationToken);
    }

    /// <summary>
    /// Queries a single page of strongly typed rows from a dataset (<c>POST /v1/datasets/{dataset}/query</c>).
    /// </summary>
    public Task<QueryResponse<TRow>> QueryDatasetAsync<TRow>(
        string dataset,
        QueryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ValidatePathSegment(dataset, nameof(dataset));

        return SendJsonAsync<QueryResponse<TRow>>(
            HttpMethod.Post,
            $"v1/datasets/{Uri.EscapeDataString(dataset)}/query",
            body: options ?? new QueryOptions(),
            includeAuth: true,
            allowRetry: true,
            cancellationToken);
    }

    /// <summary>
    /// Queries a directory dataset (defaults to <c>startup-directories</c>) returning strongly typed <see cref="DirectoryRow"/> entries.
    /// </summary>
    public Task<QueryResponse<DirectoryRow>> QueryDirectoriesAsync(
        string dataset = DatasetSlugs.StartupDirectories,
        QueryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return QueryDatasetAsync<DirectoryRow>(dataset, options, cancellationToken);
    }

    /// <summary>
    /// Streams all matching rows across multiple cursor pages from a dataset.
    /// Continues paging whenever <c>next_cursor</c> is non-empty and different from the previous cursor,
    /// even when a page contains zero rows.
    /// Every row counts towards your month. Rows come out before the next page is asked for,
    /// so you already have the earlier ones when a later page fails.
    /// </summary>
    public async IAsyncEnumerable<JsonElement> QueryAllAsync(
        string dataset,
        QueryOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ValidatePathSegment(dataset, nameof(dataset));

        var currentCursor = options?.Cursor;
        var seenCursors = new HashSet<string>(StringComparer.Ordinal);
        if (!string.IsNullOrEmpty(currentCursor))
        {
            seenCursors.Add(currentCursor);
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pageRequest = new QueryOptions
            {
                Filters = options?.Filters,
                Sort = options?.Sort,
                Limit = options?.Limit,
                Cursor = currentCursor,
            };

            var page = await QueryDatasetAsync(dataset, pageRequest, cancellationToken).ConfigureAwait(false);

            foreach (var row in page.Rows)
            {
                yield return row;
            }

            var nextCursor = page.NextCursor;
            if (string.IsNullOrEmpty(nextCursor)
                || string.Equals(nextCursor, currentCursor, StringComparison.Ordinal)
                || !seenCursors.Add(nextCursor))
            {
                yield break;
            }

            currentCursor = nextCursor;
        }
    }

    /// <summary>
    /// Creates a CSV or JSON export (<c>POST /v1/datasets/{dataset}/export</c>).
    /// This endpoint is never retried automatically to avoid creating duplicate exports.
    /// </summary>
    public Task<ExportResponse> ExportDatasetAsync(
        string dataset,
        ExportOptions options,
        CancellationToken cancellationToken = default)
    {
        ValidatePathSegment(dataset, nameof(dataset));
        ArgumentNullException.ThrowIfNull(options);

        return SendJsonAsync<ExportResponse>(
            HttpMethod.Post,
            $"v1/datasets/{Uri.EscapeDataString(dataset)}/export",
            body: options,
            includeAuth: true,
            allowRetry: false,
            cancellationToken);
    }

    /// <summary>
    /// Downloads a previously generated export as raw CSV or JSON text (<c>GET /v1/exports/{exportId}</c>).
    /// Accepts either an opaque export ID or a full export URL returned by <see cref="ExportDatasetAsync"/>.
    /// The link works for 15 minutes and 3 downloads.
    /// </summary>
    public Task<string> DownloadExportAsync(
        string exportIdOrUrl,
        CancellationToken cancellationToken = default)
    {
        ValidatePathSegment(exportIdOrUrl, nameof(exportIdOrUrl));

        Uri requestUri;
        bool includeAuth;

        if (Uri.TryCreate(exportIdOrUrl, UriKind.Absolute, out var absoluteUri)
            && (absoluteUri.Scheme == Uri.UriSchemeHttp || absoluteUri.Scheme == Uri.UriSchemeHttps))
        {
            requestUri = absoluteUri;
            includeAuth = false;
        }
        else
        {
            requestUri = new Uri(_baseUri, $"v1/exports/{Uri.EscapeDataString(exportIdOrUrl)}");
            includeAuth = false;
        }

        return SendRawAsync(
            HttpMethod.Get,
            requestUri,
            bodyJson: null,
            includeAuth: includeAuth,
            allowRetry: true,
            cancellationToken);
    }

    /// <summary>
    /// Returns which sign-in providers are enabled on the API instance (<c>GET /v1/auth/providers</c>).
    /// </summary>
    public Task<AuthProvidersResponse> GetAuthProvidersAsync(CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<AuthProvidersResponse>(
            HttpMethod.Get,
            "v1/auth/providers",
            body: null,
            includeAuth: false,
            allowRetry: true,
            cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    private async Task<T> SendJsonAsync<T>(
        HttpMethod method,
        string relativePath,
        object? body,
        bool includeAuth,
        bool allowRetry,
        CancellationToken cancellationToken)
    {
        var requestUri = new Uri(_baseUri, relativePath);
        var bodyJson = body is null ? null : JsonSerializer.Serialize(body, JsonOptions);

        var responseText = await SendRawAsync(
            method,
            requestUri,
            bodyJson,
            includeAuth,
            allowRetry,
            cancellationToken).ConfigureAwait(false);

        var deserialized = JsonSerializer.Deserialize<T>(responseText, JsonOptions);
        if (deserialized is null)
        {
            throw new DataForStartupsException(
                "Received empty or invalid JSON response from DataForStartups API.",
                (int)HttpStatusCode.OK);
        }

        return deserialized;
    }

    private async Task<string> SendRawAsync(
        HttpMethod method,
        Uri requestUri,
        string? bodyJson,
        bool includeAuth,
        bool allowRetry,
        CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var maxAttempts = allowRetry ? _maxRetries + 1 : 1;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(method, requestUri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.UserAgent.Add(UserAgentHeader);

            if (includeAuth && !string.IsNullOrEmpty(_token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            }

            if (bodyJson is not null)
            {
                request.Content = new StringContent(bodyJson, Encoding.UTF8, "application/json");
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                return responseBody;
            }

            var statusCode = response.StatusCode;
            var retryAfterSeconds = ParseRetryAfterSeconds(response, _utcNow());

            if (allowRetry && IsRetryableStatus(statusCode))
            {
                if (retryAfterSeconds.HasValue && TimeSpan.FromSeconds(retryAfterSeconds.Value) > _maxRetryDelay)
                {
                    throw CreateException(statusCode, responseBody, retryAfterSeconds);
                }

                if (attempt < maxAttempts - 1)
                {
                    var delay = retryAfterSeconds.HasValue
                        ? TimeSpan.FromSeconds(retryAfterSeconds.Value)
                        : TimeSpan.FromMilliseconds(Math.Min(250.0 * Math.Pow(2, attempt), _maxRetryDelay.TotalMilliseconds));

                    if (delay > TimeSpan.Zero)
                    {
                        await _delayAsync(delay, cancellationToken).ConfigureAwait(false);
                    }

                    continue;
                }
            }

            throw CreateException(statusCode, responseBody, retryAfterSeconds);
        }

        throw new DataForStartupsException("Request failed after exhausting retry attempts.", 0);
    }

    private static bool IsRetryableStatus(HttpStatusCode statusCode)
    {
        return statusCode is HttpStatusCode.TooManyRequests
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;
    }

    internal static double? ParseRetryAfterSeconds(HttpResponseMessage response, DateTimeOffset utcNow)
    {
        if (response.Headers.TryGetValues("Retry-After", out var values))
        {
            foreach (var raw in values)
            {
                var trimmed = raw?.Trim();
                if (string.IsNullOrEmpty(trimmed))
                {
                    continue;
                }

                if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var deltaSeconds)
                    && !double.IsNaN(deltaSeconds)
                    && !double.IsInfinity(deltaSeconds)
                    && deltaSeconds >= 0)
                {
                    return deltaSeconds;
                }

                if (DateTimeOffset.TryParse(
                        trimmed,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                        out var retryDate))
                {
                    return Math.Max(0.0, (retryDate - utcNow).TotalSeconds);
                }
            }
        }

        var parsed = response.Headers.RetryAfter;
        if (parsed?.Delta is TimeSpan delta)
        {
            return Math.Max(0.0, delta.TotalSeconds);
        }

        if (parsed?.Date is DateTimeOffset date)
        {
            return Math.Max(0.0, (date - utcNow).TotalSeconds);
        }

        return null;
    }

    private DataForStartupsException CreateException(
        HttpStatusCode statusCode,
        string responseBody,
        double? retryAfterSeconds)
    {
        ApiErrorPayload? payload = null;
        if (!string.IsNullOrWhiteSpace(responseBody))
        {
            try
            {
                payload = JsonSerializer.Deserialize<ApiErrorPayload>(responseBody, JsonOptions);
            }
            catch (JsonException)
            {
                // Ignore non-JSON error bodies and fall back to status-based message.
            }
        }

        var statusInt = (int)statusCode;
        var errorCode = TokenSanitizer.SanitizeNullable(payload?.Error, _token);
        var message = !string.IsNullOrWhiteSpace(payload?.Message)
            ? TokenSanitizer.Sanitize(payload.Message, _token)
            : $"DataForStartups API request failed with HTTP {statusInt} ({statusCode}).";

        return statusInt switch
        {
            401 or 403 => new AuthenticationException(
                message,
                statusInt,
                errorCode ?? (statusInt == 401 ? "unauthorized" : "insufficient_scope")),
            402 => new PaymentRequiredException(
                message,
                TokenSanitizer.SanitizeNullable(payload?.CheckoutUrl, _token),
                errorCode ?? "payment_required",
                resetsAt: TokenSanitizer.SanitizeNullable(payload?.ResetsAt, _token)),
            429 => new RateLimitException(
                message,
                retryAfterSeconds,
                errorCode ?? "rate_limited"),
            404 => new NotFoundException(
                message,
                errorCode ?? "not_found"),
            400 => new InvalidRequestException(
                message,
                errorCode ?? "invalid_request"),
            _ => new DataForStartupsException(message, statusInt, errorCode),
        };
    }

    private static void ValidatePathSegment(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        }
    }
}
