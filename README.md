# DataForStartups C# (.NET) SDK

Official C# (.NET 8) SDK for the [DataForStartups](https://dataforstartups.io) REST API. Zero third-party runtime dependencies — built directly on `System.Net.Http` and `System.Text.Json`.

## Installation

```bash
dotnet add package DataForStartups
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

// 4. Stream all rows across cursor pages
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

## Error Handling

All API errors throw typed subclasses of `DataForStartupsException` and never expose the `Authorization` header or Bearer token in messages, properties, or string representations:

| HTTP Status | Exception | Extra Properties |
| --- | --- | --- |
| `400` | `InvalidRequestException` | `ErrorCode` (`invalid_filter`, `invalid_request`) |
| `401`, `403` | `AuthenticationException` | `ErrorCode` (`unauthorized`, `insufficient_scope`) |
| `402` | `PaymentRequiredException` | `CheckoutUrl` |
| `404` | `NotFoundException` | `ErrorCode` (`not_found`) |
| `429` | `RateLimitException` | `RetryAfterSeconds` |

## Retries & Pagination

- Safe read endpoints (`GET` and `POST /v1/datasets/{dataset}/query`) automatically retry up to `MaxRetries` (default `2`) on HTTP `429`, `502`, `503`, and `504`, honoring `Retry-After` (delta-seconds or HTTP-date).
- If `Retry-After` exceeds `MaxRetryDelay` (default `10s`), the client fails fast immediately without sleeping.
- `ExportDatasetAsync` (`POST /v1/datasets/{dataset}/export`) is never retried automatically to avoid creating duplicate exports.
- `QueryAllAsync` continues paging whenever `next_cursor` is non-empty and different from the previous cursor, even when an intermediate page has zero rows.

## Development

```bash
# Verify pinned OpenAPI contract digest
(cd openapi && sha256sum -c contract.sha256)

# Build and run unit tests
dotnet test --configuration Release
```

## License

MIT — see [LICENSE](LICENSE).
