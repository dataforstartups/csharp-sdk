# Changelog

All notable changes to this project will be documented in this file.

## [0.1.0] - 2026-12-23

### Added
- Initial release of the official `DataForStartups` C# (.NET 8) SDK with zero third-party runtime dependencies.
- `DataForStartupsClient` supporting `ListDatasetsAsync`, `DescribeDatasetAsync`, `QueryDatasetAsync`, `QueryDirectoriesAsync`, `QueryAllAsync`, `ExportDatasetAsync`, `DownloadExportAsync`, and `GetAuthProvidersAsync`.
- Typed exception hierarchy (`DataForStartupsException`, `AuthenticationException`, `PaymentRequiredException`, `RateLimitException`, `NotFoundException`, `InvalidRequestException`) with token redaction.
- Safe-read retry logic with `Retry-After` (delta-seconds and HTTP-date) support, fail-fast enforcement when `Retry-After > MaxRetryDelay`, and non-retried exports.
- Pinned OpenAPI contract (`openapi/openapi.json` and `openapi/contract.sha256`) and GitHub Actions CI workflow.
