# DataForStartups C# (.NET) SDK

Official C# (.NET 8) SDK for the [DataForStartups](https://dataforstartups.io) REST API. Zero third-party runtime dependencies — built directly on `System.Net.Http` and `System.Text.Json`.

## Installation

The SDK is not on NuGet yet. Clone it next to your project and add it as a reference. You need the .NET 8 SDK or newer.

```bash
git clone https://github.com/dataforstartups/csharp-sdk.git
dotnet add YourProject/YourProject.csproj reference csharp-sdk/src/DataForStartups/DataForStartups.csproj
```

## Authentication

Pass a Bearer token via `DataForStartupsOptions.Token` (or `ApiKey`), or set one of these environment variables (checked in order):

1. `DATAFORSTARTUPS_API_KEY`
2. `DFS_TOKEN`
3. `DATAFORSTARTUPS_TOKEN`

## Quickstart

```csharp
using DataForStartups;

using var client = new DataForStartupsClient(new DataForStartupsOptions
{
    Token = Environment.GetEnvironmentVariable("DATAFORSTARTUPS_API_KEY"),
});

// 1. Discover datasets
var datasets = await client.ListDatasetsAsync();

// 2. Inspect dataset schema and allowed enum values
var schema = await client.DescribeDatasetAsync(DatasetSlugs.StartupDirectories);

// 3. Query strongly typed directory rows
var page = await client.QueryDirectoriesAsync(
    DatasetSlugs.StartupDirectories,
    new QueryOptions
    {
        Filters = new Dictionary<string, object?>
        {
            ["cost"] = "free",
            ["status"] = "live",
            ["requires_backlink"] = false,
        },
        Sort = "last_verified",
        Limit = 25,
    });

// 4. Stream all rows across cursor pages. Each one counts towards your month
await foreach (var row in client.QueryAllAsync(DatasetSlugs.OssPerks))
{
    Console.WriteLine(row.GetProperty("id").GetString());
}

// 5. Create and download an export (paid plans)
var export = await client.ExportDatasetAsync(
    DatasetSlugs.StartupDirectories,
    new ExportOptions { Format = ExportFormats.Csv });

var csv = await client.DownloadExportAsync(export.Url);

// 6. Inspect enabled authentication providers
var providers = await client.GetAuthProvidersAsync();
```

## Datasets and rows

There are 11 datasets: `startup-directories`, `mcp-directories`, `design-directories`, `mac-app-directories`, `startup-credits`, `oss-perks`, `angel-investors`, `ambassador-programs`, `founder-posts`, `ugc-posts` and `x-launches`. A new dataset works without a new version of this SDK.

| Plan | Rows a month |
| --- | --- |
| Free | 300 |
| Founder, Lifetime | 3,000 |
| Team | 10,000 |

- Every row you get counts, also one you got before. The rows of an export count too.
- The Free plan gets 25 rows each of `founder-posts` and `ugc-posts`. Keep `limit` at 25 or lower for these two. `PreviewLimited` is then true.
- Exports need a paid plan. A download link works for 15 minutes and 3 downloads.
- When fewer rows are left than you asked for, you get those. The next call fails with `row_limit_reached`.

## Error Handling

All API errors throw typed subclasses of `DataForStartupsException` and never expose the `Authorization` header or Bearer token in messages, properties, or string representations:

| HTTP Status | Exception | Extra Properties |
| --- | --- | --- |
| `400` | `InvalidRequestException` | `ErrorCode` (`invalid_filter`, `invalid_request`) |
| `401`, `403` | `AuthenticationException` | `ErrorCode` (`unauthorized`, `insufficient_scope`) |
| `402` | `PaymentRequiredException` | `ErrorCode` (`payment_required`, `row_limit_reached`), `CheckoutUrl`, `ResetsAt` |
| `404` | `NotFoundException` | `ErrorCode` (`not_found`) |
| `429` | `RateLimitException` | `RetryAfterSeconds` |

`ErrorCode` is `payment_required` when your plan does not include it, or `row_limit_reached` when you used the rows of this month or a file needs more than you have left. It is always the code the API sent, also one this SDK does not know.

## Retries & Pagination

- Safe read endpoints (`GET` and `POST /v1/datasets/{dataset}/query`) automatically retry up to `MaxRetries` (default `2`) on HTTP `429`, `502`, `503`, and `504`, honoring `Retry-After` (delta-seconds or HTTP-date).
- If `Retry-After` exceeds `MaxRetryDelay` (default `10s`), the client fails fast immediately without sleeping.
- The API answers too many calls with `Retry-After: 60`. That is longer than the default `MaxRetryDelay`, so you get `RateLimitException` right away. Set `MaxRetryDelay` to 60 seconds or more to wait instead.
- `ExportDatasetAsync` (`POST /v1/datasets/{dataset}/export`) is never retried automatically to avoid creating duplicate exports.
- `QueryAllAsync` continues paging whenever `next_cursor` is non-empty and different from the previous cursor, even when an intermediate page has zero rows. It gives you the rows of a page before it asks for the next, so keep each row as it arrives. Then you still have them when a later page fails.

## Development

```bash
# Verify pinned OpenAPI contract digest
(cd openapi && sha256sum -c contract.sha256)

# Build and run unit tests
dotnet test --configuration Release
```

## License

MIT — see [LICENSE](LICENSE).
