# Changelog

All notable changes to this project will be documented in this file.

## [0.2.0] - 2026-12-31

Works with version 1.1.0 of the API.

### Added
- `DatasetSlugs` has the four new datasets, `ambassador-programs`, `founder-posts`, `ugc-posts` and `angel-investors`.
- `Access` on `DatasetSummary` and `DatasetDescription`, and `PreviewLimited` on `QueryResponse`.
- `PaymentRequiredException.ResetsAt` says when you get new rows after `row_limit_reached`.
- A daily check that the bundled API contract still matches the live API.

### Changed
- The README explains the rows a month of each plan, the 15 minutes and 3 downloads of an export link, how to keep rows when a later page fails, and how to install from source.

### Fixed
- The repository address in the package.

## [0.1.0] - 2026-12-23

### Added
- Initial release of the official `DataForStartups` C# (.NET 8) SDK with zero third-party runtime dependencies.
- `DataForStartupsClient` supporting `ListDatasetsAsync`, `DescribeDatasetAsync`, `QueryDatasetAsync`, `QueryDirectoriesAsync`, `QueryAllAsync`, `ExportDatasetAsync`, `DownloadExportAsync`, and `GetAuthProvidersAsync`.
- Typed exception hierarchy (`DataForStartupsException`, `AuthenticationException`, `PaymentRequiredException`, `RateLimitException`, `NotFoundException`, `InvalidRequestException`) with token redaction.
- Safe-read retry logic with `Retry-After` (delta-seconds and HTTP-date) support, fail-fast enforcement when `Retry-After > MaxRetryDelay`, and non-retried exports.
- Pinned OpenAPI contract (`openapi/openapi.json` and `openapi/contract.sha256`) and GitHub Actions CI workflow.
