using System.Net;
using System.Text.Json;
using Xunit;

namespace DataForStartups.Tests;

public sealed class DataForStartupsClientTests
{
    private const string TestBaseUrl = "https://api.dataforstartups.io";

    [Fact]
    public async Task ListDatasetsAsync_SendsBearerAuth_AndParsesAllElevenDatasets()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """
                {
                  "datasets": [
                    { "id": "startup-directories", "title": "Startup Directories", "description": "Directories", "schema_family": "directory", "fields": ["id", "name"], "updated_at": "2026-12-21" },
                    { "id": "mcp-directories", "title": "MCP Directories", "description": "MCP", "schema_family": "directory", "fields": ["id", "name"], "updated_at": "2026-12-21" },
                    { "id": "design-directories", "title": "Design Directories", "description": "Design", "schema_family": "directory", "fields": ["id", "name"], "updated_at": "2026-12-21" },
                    { "id": "mac-app-directories", "title": "Mac App Directories", "description": "Mac", "schema_family": "directory", "fields": ["id", "name"], "updated_at": "2026-12-21" },
                    { "id": "x-launches", "title": "X Launches", "description": "Launches", "schema_family": "x_launch", "fields": ["id", "likes"], "updated_at": "2026-12-21" },
                    { "id": "startup-credits", "title": "Startup Credits", "description": "Credits", "schema_family": "perk", "fields": ["id", "value_usd"], "updated_at": "2026-12-21" },
                    { "id": "oss-perks", "title": "OSS Perks", "description": "Perks", "schema_family": "perk", "fields": ["id", "provider"], "updated_at": "2026-12-21" },
                    { "id": "ambassador-programs", "title": "Ambassador Programs", "description": "Programs", "schema_family": "ambassador", "access": "free", "fields": ["id", "company"], "updated_at": "2026-12-21" },
                    { "id": "founder-posts", "title": "Founder Posts", "description": "Posts", "schema_family": "post", "access": "paid", "fields": ["id", "hook"], "updated_at": "2026-12-21" },
                    { "id": "ugc-posts", "title": "UGC Posts", "description": "Videos", "schema_family": "ugc", "access": "paid", "fields": ["id", "brand"], "updated_at": "2026-12-21" },
                    { "id": "angel-investors", "title": "Angel Investors", "description": "Angels", "schema_family": "angel", "access": "free", "fields": ["id", "name"], "updated_at": "2026-12-21" }
                  ]
                }
                """));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_live_secret_token",
            BaseUrl = TestBaseUrl,
            HttpClient = httpClient,
        });

        var datasets = await client.ListDatasetsAsync();

        Assert.Equal(11, datasets.Count);
        Assert.Equal("startup-directories", datasets[0].Id);
        Assert.Equal("directory", datasets[0].SchemaFamily);
        Assert.Equal("x_launch", datasets[4].SchemaFamily);
        Assert.Equal("perk", datasets[6].SchemaFamily);
        Assert.Equal(
            [DatasetSlugs.AmbassadorPrograms, DatasetSlugs.FounderPosts, DatasetSlugs.UgcPosts, DatasetSlugs.AngelInvestors],
            datasets.Skip(7).Select(d => d.Id));
        Assert.Equal(["free", "paid", "paid", "free"], datasets.Skip(7).Select(d => d.Access));

        var req = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, req.Method);
        Assert.Equal("https://api.dataforstartups.io/v1/datasets", req.RequestUri.ToString());
        Assert.Equal("Bearer dfs_live_secret_token", req.AuthorizationHeader);
        Assert.Null(httpClient.DefaultRequestHeaders.Authorization);
    }

    [Fact]
    public async Task DescribeDatasetAsync_ReturnsSchemaAndEnumValues()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """
                {
                  "dataset": "startup-directories",
                  "title": "Startup Directories",
                  "description": "Verified startup directories.",
                  "schema_family": "directory",
                  "updated_at": "2026-12-21",
                  "fields": [
                    { "name": "cost", "type": "enum", "values": ["free", "paid", "freemium"], "description": "Cost model" }
                  ]
                }
                """));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var desc = await client.DescribeDatasetAsync("startup-directories");

        Assert.Equal("startup-directories", desc.Dataset);
        Assert.Equal("directory", desc.SchemaFamily);
        var field = Assert.Single(desc.Fields);
        Assert.Equal("cost", field.Name);
        Assert.Equal(["free", "paid", "freemium"], field.Values);

        var req = Assert.Single(handler.Requests);
        Assert.Equal("https://api.dataforstartups.io/v1/datasets/startup-directories", req.RequestUri.ToString());
    }

    [Fact]
    public async Task QueryDatasetAsync_HandlesEmptyPage()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [], "next_cursor": null}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var result = await client.QueryDatasetAsync(
            DatasetSlugs.StartupDirectories,
            new QueryOptions
            {
                Filters = new Dictionary<string, object?> { ["cost"] = "free", ["requires_backlink"] = false },
                Sort = "last_verified",
                Limit = 10,
            });

        Assert.Empty(result.Rows);
        Assert.Null(result.NextCursor);

        var req = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Equal("https://api.dataforstartups.io/v1/datasets/startup-directories/query", req.RequestUri.ToString());
        Assert.NotNull(req.Body);
        using var doc = JsonDocument.Parse(req.Body!);
        Assert.Equal("free", doc.RootElement.GetProperty("filters").GetProperty("cost").GetString());
        Assert.False(doc.RootElement.GetProperty("filters").GetProperty("requires_backlink").GetBoolean());
        Assert.Equal("last_verified", doc.RootElement.GetProperty("sort").GetString());
        Assert.Equal(10, doc.RootElement.GetProperty("limit").GetInt32());
        Assert.False(doc.RootElement.TryGetProperty("cursor", out _));
    }

    [Fact]
    public async Task QueryDirectoriesAsync_ReturnsTypedDirectoryRows()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """
                {
                  "rows": [
                    {
                      "id": "awesome-mac",
                      "name": "awesome-mac",
                      "url": "https://github.com/jaywcjlove/awesome-mac",
                      "submit_url": "https://github.com/jaywcjlove/awesome-mac/pulls",
                      "dataset": "mac-app-directories",
                      "kind": "github_list",
                      "submit_via": "pull_request",
                      "cost": "free",
                      "price_usd": null,
                      "link_rel": "unknown",
                      "requires_account": true,
                      "requires_backlink": false,
                      "status": "live",
                      "last_verified": "2026-12-21",
                      "domain_rating": 96
                    }
                  ],
                  "next_cursor": null
                }
                """));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var page = await client.QueryDirectoriesAsync(DatasetSlugs.MacAppDirectories);

        var row = Assert.Single(page.Rows);
        Assert.Equal("awesome-mac", row.Id);
        Assert.Equal("free", row.Cost);
        Assert.Equal(96, row.DomainRating);
        Assert.True(row.RequiresAccount);
        Assert.False(row.RequiresBacklink);
    }

    [Fact]
    public async Task QueryAllAsync_ContinuesPagingThroughEmptyPageWithNewNextCursor()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [{"id": "row-1"}], "next_cursor": "cursor-2"}"""),
            // Empty page with a non-empty, different next_cursor: MUST continue paging!
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [], "next_cursor": "cursor-3"}"""),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [{"id": "row-2"}, {"id": "row-3"}], "next_cursor": null}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var ids = new List<string>();
        await foreach (var row in client.QueryAllAsync(DatasetSlugs.StartupDirectories, new QueryOptions { Limit = 2 }))
        {
            ids.Add(row.GetProperty("id").GetString()!);
        }

        Assert.Equal(["row-1", "row-2", "row-3"], ids);
        Assert.Equal(3, handler.Requests.Count);

        using var body1 = JsonDocument.Parse(handler.Requests[0].Body!);
        Assert.False(body1.RootElement.TryGetProperty("cursor", out _));

        using var body2 = JsonDocument.Parse(handler.Requests[1].Body!);
        Assert.Equal("cursor-2", body2.RootElement.GetProperty("cursor").GetString());

        using var body3 = JsonDocument.Parse(handler.Requests[2].Body!);
        Assert.Equal("cursor-3", body3.RootElement.GetProperty("cursor").GetString());
    }

    [Fact]
    public async Task QueryAllAsync_StopsWhenNextCursorRepeatsPreviousCursor()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [{"id": "row-1"}], "next_cursor": "cursor-1"}"""),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [{"id": "row-2"}], "next_cursor": "cursor-1"}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var ids = new List<string>();
        await foreach (var row in client.QueryAllAsync(DatasetSlugs.StartupDirectories))
        {
            ids.Add(row.GetProperty("id").GetString()!);
        }

        Assert.Equal(["row-1", "row-2"], ids);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "unauthorized")]
    [InlineData(HttpStatusCode.Forbidden, "insufficient_scope")]
    public async Task AuthErrors_401And403_ThrowAuthenticationException_AndNeverLeakTokenOrAuthorizationHeader(
        HttpStatusCode statusCode,
        string errorCode)
    {
        const string secretToken = "dfs_super_secret_token_987654321";

        // Even if an upstream error echoes the token or Authorization header, the SDK MUST NOT leak it.
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                statusCode,
                $$"""
                {
                  "error": "{{errorCode}}",
                  "message": "Rejected Authorization: Bearer {{secretToken}} for token {{secretToken}}"
                }
                """));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = secretToken,
            HttpClient = httpClient,
        });

        var ex = await Assert.ThrowsAsync<AuthenticationException>(() => client.ListDatasetsAsync());

        Assert.Equal((int)statusCode, ex.StatusCode);
        Assert.Equal(errorCode, ex.ErrorCode);

        var serialized = JsonSerializer.Serialize(new { ex.Message, ex.StatusCode, ex.ErrorCode });
        Assert.DoesNotContain(secretToken, ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(secretToken, ex.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(secretToken, serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("Bearer " + secretToken, ex.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PaymentRequired_402_ThrowsPaymentRequiredExceptionWithCheckoutUrl()
    {
        const string checkoutUrl = "https://checkout.dodopayments.com/session/abc123";
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.PaymentRequired,
                $$"""
                {
                  "error": "payment_required",
                  "message": "Free plan 25-row limit reached.",
                  "checkout_url": "{{checkoutUrl}}"
                }
                """));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var ex = await Assert.ThrowsAsync<PaymentRequiredException>(
            () => client.QueryDatasetAsync(DatasetSlugs.StartupDirectories));

        Assert.Equal(402, ex.StatusCode);
        Assert.Equal("payment_required", ex.ErrorCode);
        Assert.Equal(checkoutUrl, ex.CheckoutUrl);
    }

    [Fact]
    public async Task UnknownDatasetFamilyAccessAndErrorCode_AreKept()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"datasets": [{"id": "moon-landings", "title": "Moon Landings", "description": "Not real", "schema_family": "lunar", "access": "invite_only", "fields": ["id"], "updated_at": "2026-12-31"}]}"""),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"dataset": "moon-landings", "title": "Moon Landings", "description": "Not real", "schema_family": "lunar", "access": "invite_only", "updated_at": "2026-12-31", "fields": [{"name": "crater", "type": "geo_shape", "description": "Where"}]}"""),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [{"id": "m1"}], "next_cursor": null, "preview_limited": true}"""),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.Conflict,
                """{"error": "moon_closed", "message": "Come back later."}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var summary = Assert.Single(await client.ListDatasetsAsync());
        Assert.Equal("moon-landings", summary.Id);
        Assert.Equal("lunar", summary.SchemaFamily);
        Assert.Equal("invite_only", summary.Access);

        var description = await client.DescribeDatasetAsync(summary.Id);
        Assert.Equal("lunar", description.SchemaFamily);
        Assert.Equal("invite_only", description.Access);
        Assert.Equal("geo_shape", Assert.Single(description.Fields).Type);

        var page = await client.QueryDatasetAsync(summary.Id);
        Assert.Equal("m1", Assert.Single(page.Rows).GetProperty("id").GetString());
        Assert.True(page.PreviewLimited);

        var ex = await Assert.ThrowsAsync<DataForStartupsException>(
            () => client.ExportDatasetAsync(summary.Id, new ExportOptions()));
        Assert.Equal("moon_closed", ex.ErrorCode);
        Assert.Equal("Come back later.", ex.Message);
    }

    [Fact]
    public async Task QueryAllAsync_HandsOverEarlierRows_BeforeRowLimitReachedWithResetsAt()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [{"id": "a1"}, {"id": "a2"}], "next_cursor": "cursor-2"}"""),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.PaymentRequired,
                """{"error": "row_limit_reached", "message": "You used the 10,000 rows of this month.", "resets_at": "2027-01-01T00:00:00.000Z"}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var ids = new List<string?>();
        var ex = await Assert.ThrowsAsync<PaymentRequiredException>(async () =>
        {
            await foreach (var row in client.QueryAllAsync(DatasetSlugs.AngelInvestors))
            {
                ids.Add(row.GetProperty("id").GetString());
            }
        });

        Assert.Equal(["a1", "a2"], ids);
        Assert.Equal("row_limit_reached", ex.ErrorCode);
        Assert.Equal("You used the 10,000 rows of this month.", ex.Message);
        Assert.Equal("2027-01-01T00:00:00.000Z", ex.ResetsAt);
        Assert.Null(ex.CheckoutUrl);
    }

    [Fact]
    public async Task InvalidRequest_400_AndNotFound_404_ThrowTypedExceptions()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.BadRequest,
                """{"error": "invalid_filter", "message": "Unknown filter field 'bogus'."}"""),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.NotFound,
                """{"error": "not_found", "message": "Dataset not found."}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var badReq = await Assert.ThrowsAsync<InvalidRequestException>(
            () => client.QueryDatasetAsync(DatasetSlugs.StartupDirectories));
        Assert.Equal(400, badReq.StatusCode);
        Assert.Equal("invalid_filter", badReq.ErrorCode);

        var notFound = await Assert.ThrowsAsync<NotFoundException>(
            () => client.DescribeDatasetAsync("does-not-exist"));
        Assert.Equal(404, notFound.StatusCode);
        Assert.Equal("not_found", notFound.ErrorCode);
    }

    [Fact]
    public async Task SafeReads_RetryOn429WithDeltaSecondsRetryAfter_AndSucceed()
    {
        var delays = new List<TimeSpan>();
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.TooManyRequests,
                """{"error": "rate_limited", "message": "Slow down"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", "2")),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.ServiceUnavailable,
                """{"error": "unavailable", "message": "Try again"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", "1")),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"datasets": []}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
            MaxRetries = 2,
            MaxRetryDelay = TimeSpan.FromSeconds(10),
            DelayAsync = (d, _) =>
            {
                delays.Add(d);
                return Task.CompletedTask;
            },
        });

        var datasets = await client.ListDatasetsAsync();

        Assert.Empty(datasets);
        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal([TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1)], delays);
    }

    [Fact]
    public async Task SafeReads_RetryOn429WithHttpDateRetryAfter_AndHonorComputedDelay()
    {
        var fixedNow = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var retryAt = fixedNow.AddSeconds(4);
        var delays = new List<TimeSpan>();

        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.TooManyRequests,
                """{"error": "rate_limited", "message": "Slow down"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", retryAt.ToString("R"))),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"rows": [], "next_cursor": null}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
            MaxRetries = 2,
            MaxRetryDelay = TimeSpan.FromSeconds(10),
            UtcNow = () => fixedNow,
            DelayAsync = (d, _) =>
            {
                delays.Add(d);
                return Task.CompletedTask;
            },
        });

        var page = await client.QueryDatasetAsync(DatasetSlugs.StartupDirectories);

        Assert.Empty(page.Rows);
        Assert.Equal(2, handler.Requests.Count);
        var recordedDelay = Assert.Single(delays);
        Assert.Equal(TimeSpan.FromSeconds(4), recordedDelay);
    }

    [Fact]
    public async Task SafeReads_FailFastWithoutSleeping_WhenRetryAfterExceedsMaxRetryDelay()
    {
        var delays = new List<TimeSpan>();
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.TooManyRequests,
                """{"error": "rate_limited", "message": "Retry later"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", "30")));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
            MaxRetries = 2,
            MaxRetryDelay = TimeSpan.FromSeconds(10),
            DelayAsync = (d, _) =>
            {
                delays.Add(d);
                return Task.CompletedTask;
            },
        });

        var ex = await Assert.ThrowsAsync<RateLimitException>(() => client.ListDatasetsAsync());

        Assert.Equal(429, ex.StatusCode);
        Assert.Equal(30.0, ex.RetryAfterSeconds);
        Assert.Single(handler.Requests);
        Assert.Empty(delays);
    }

    [Fact]
    public async Task SafeReads_FailFastWithoutSleeping_WhenHttpDateRetryAfterExceedsMaxRetryDelay()
    {
        var fixedNow = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var retryAt = fixedNow.AddSeconds(45);
        var delays = new List<TimeSpan>();

        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.TooManyRequests,
                """{"error": "rate_limited", "message": "Retry later"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", retryAt.ToString("R"))));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
            MaxRetries = 2,
            MaxRetryDelay = TimeSpan.FromSeconds(10),
            UtcNow = () => fixedNow,
            DelayAsync = (d, _) =>
            {
                delays.Add(d);
                return Task.CompletedTask;
            },
        });

        var ex = await Assert.ThrowsAsync<RateLimitException>(() => client.ListDatasetsAsync());

        Assert.Equal(429, ex.StatusCode);
        Assert.Equal(45.0, ex.RetryAfterSeconds);
        Assert.Single(handler.Requests);
        Assert.Empty(delays);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task ExportDatasetAsync_NeverRetriesAutomatically(HttpStatusCode statusCode)
    {
        var delays = new List<TimeSpan>();
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                statusCode,
                """{"error": "transient", "message": "Temporary failure"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", "1")),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"url": "https://api.dataforstartups.io/v1/exports/should-not-run", "expires_at": "2026-12-23T02:00:00.000Z"}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
            MaxRetries = 3,
            DelayAsync = (d, _) =>
            {
                delays.Add(d);
                return Task.CompletedTask;
            },
        });

        await Assert.ThrowsAnyAsync<DataForStartupsException>(
            () => client.ExportDatasetAsync(
                DatasetSlugs.StartupDirectories,
                new ExportOptions { Format = ExportFormats.Csv }));

        Assert.Single(handler.Requests);
        Assert.Empty(delays);
    }

    [Fact]
    public async Task ExportDatasetAsync_AndDownloadExportAsync_Succeed()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"url": "https://api.dataforstartups.io/v1/exports/9e5f1a20-7c4d-4c8b-9f12-1a2b3c4d5e6f", "expires_at": "2026-12-23T02:00:00.000Z"}"""),
            MockHttpMessageHandler.TextResponse(HttpStatusCode.OK, "id,name\nawesome-mac,awesome-mac\n"),
            MockHttpMessageHandler.TextResponse(HttpStatusCode.OK, "id,name\nfrom-url,from-url\n"));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
        });

        var export = await client.ExportDatasetAsync(
            DatasetSlugs.StartupDirectories,
            new ExportOptions
            {
                Format = ExportFormats.Csv,
                Filters = new Dictionary<string, object?> { ["cost"] = "free" },
            });

        Assert.Equal("https://api.dataforstartups.io/v1/exports/9e5f1a20-7c4d-4c8b-9f12-1a2b3c4d5e6f", export.Url);
        Assert.Equal("2026-12-23T02:00:00.000Z", export.ExpiresAt);

        var csvById = await client.DownloadExportAsync("9e5f1a20-7c4d-4c8b-9f12-1a2b3c4d5e6f");
        Assert.Contains("awesome-mac", csvById);

        var csvByUrl = await client.DownloadExportAsync(export.Url);
        Assert.Contains("from-url", csvByUrl);

        Assert.Equal("https://api.dataforstartups.io/v1/exports/9e5f1a20-7c4d-4c8b-9f12-1a2b3c4d5e6f", handler.Requests[1].RequestUri.ToString());
        Assert.Null(handler.Requests[1].AuthorizationHeader);
        Assert.Null(handler.Requests[2].AuthorizationHeader);
    }

    [Fact]
    public async Task GetAuthProvidersAsync_ReturnsEnabledProviders_WithoutRequiringToken()
    {
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                """{"email_otp": true, "google": true, "github": false}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            HttpClient = httpClient,
        });

        var providers = await client.GetAuthProvidersAsync();

        Assert.True(providers.EmailOtp);
        Assert.True(providers.Google);
        Assert.False(providers.Github);

        var req = Assert.Single(handler.Requests);
        Assert.Equal("https://api.dataforstartups.io/v1/auth/providers", req.RequestUri.ToString());
        Assert.Null(req.AuthorizationHeader);
    }

    [Fact]
    public async Task TokenResolution_FallsBackToEnvironmentVariablesInPriorityOrder()
    {
        var prevApiKey = Environment.GetEnvironmentVariable("DATAFORSTARTUPS_API_KEY");
        var prevDfsToken = Environment.GetEnvironmentVariable("DFS_TOKEN");
        var prevToken = Environment.GetEnvironmentVariable("DATAFORSTARTUPS_TOKEN");

        try
        {
            Environment.SetEnvironmentVariable("DATAFORSTARTUPS_API_KEY", null);
            Environment.SetEnvironmentVariable("DFS_TOKEN", "dfs_from_cli_env");
            Environment.SetEnvironmentVariable("DATAFORSTARTUPS_TOKEN", "dfs_from_fallback_env");

            var handler = new MockHttpMessageHandler(
                MockHttpMessageHandler.JsonResponse(HttpStatusCode.OK, """{"datasets": []}"""));

            using var httpClient = new HttpClient(handler);
            using var client = new DataForStartupsClient(new DataForStartupsOptions
            {
                HttpClient = httpClient,
            });

            await client.ListDatasetsAsync();
            Assert.Equal("Bearer dfs_from_cli_env", handler.Requests[0].AuthorizationHeader);
        }
        finally
        {
            Environment.SetEnvironmentVariable("DATAFORSTARTUPS_API_KEY", prevApiKey);
            Environment.SetEnvironmentVariable("DFS_TOKEN", prevDfsToken);
            Environment.SetEnvironmentVariable("DATAFORSTARTUPS_TOKEN", prevToken);
        }
    }

    [Fact]
    public async Task SafeReads_ExhaustRetriesOnRepeated429_AndThrowRateLimitException()
    {
        var delays = new List<TimeSpan>();
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.TooManyRequests,
                """{"error": "rate_limited", "message": "Still limited"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", "1")),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.TooManyRequests,
                """{"error": "rate_limited", "message": "Still limited"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", "2")),
            MockHttpMessageHandler.JsonResponse(
                HttpStatusCode.TooManyRequests,
                """{"error": "rate_limited", "message": "Still limited"}""",
                r => r.Headers.TryAddWithoutValidation("Retry-After", "3")));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
            MaxRetries = 2,
            MaxRetryDelay = TimeSpan.FromSeconds(10),
            DelayAsync = (d, _) =>
            {
                delays.Add(d);
                return Task.CompletedTask;
            },
        });

        var ex = await Assert.ThrowsAsync<RateLimitException>(() => client.ListDatasetsAsync());

        Assert.Equal(429, ex.StatusCode);
        Assert.Equal(3.0, ex.RetryAfterSeconds);
        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal([TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)], delays);
    }

    [Fact]
    public async Task SafeReads_RetryOn502And504WithoutRetryAfter_UsingExponentialBackoff()
    {
        var delays = new List<TimeSpan>();
        var handler = new MockHttpMessageHandler(
            MockHttpMessageHandler.JsonResponse(HttpStatusCode.BadGateway, """{"error":"bad_gateway","message":"Upstream error"}"""),
            MockHttpMessageHandler.JsonResponse(HttpStatusCode.GatewayTimeout, """{"error":"gateway_timeout","message":"Timeout"}"""),
            MockHttpMessageHandler.JsonResponse(HttpStatusCode.OK, """{"datasets": []}"""));

        using var httpClient = new HttpClient(handler);
        using var client = new DataForStartupsClient(new DataForStartupsOptions
        {
            Token = "dfs_token",
            HttpClient = httpClient,
            MaxRetries = 2,
            DelayAsync = (d, _) =>
            {
                delays.Add(d);
                return Task.CompletedTask;
            },
        });

        var result = await client.ListDatasetsAsync();

        Assert.Empty(result);
        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal([TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(500)], delays);
    }

    [Fact]
    public void Constructor_ValidatesOptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new DataForStartupsClient(new DataForStartupsOptions { MaxRetries = -1 }));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new DataForStartupsClient(new DataForStartupsOptions { MaxRetryDelay = TimeSpan.FromSeconds(-1) }));

        Assert.Throws<ArgumentException>(() =>
            new DataForStartupsClient(new DataForStartupsOptions { BaseUrl = "not-a-uri" }));
    }
}
