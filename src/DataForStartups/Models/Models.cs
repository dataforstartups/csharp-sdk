using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataForStartups;

/// <summary>
/// Known dataset slugs exposed by the DataForStartups API. A slug that is not listed here works too.
/// </summary>
public static class DatasetSlugs
{
    /// <summary>Startup directories dataset (<c>directory</c> schema family).</summary>
    public const string StartupDirectories = "startup-directories";

    /// <summary>MCP directories dataset (<c>directory</c> schema family).</summary>
    public const string McpDirectories = "mcp-directories";

    /// <summary>Design directories dataset (<c>directory</c> schema family).</summary>
    public const string DesignDirectories = "design-directories";

    /// <summary>Mac app directories dataset (<c>directory</c> schema family).</summary>
    public const string MacAppDirectories = "mac-app-directories";

    /// <summary>X launches dataset (<c>x_launch</c> schema family).</summary>
    public const string XLaunches = "x-launches";

    /// <summary>Startup credits dataset (<c>perk</c> schema family).</summary>
    public const string StartupCredits = "startup-credits";

    /// <summary>OSS perks dataset (<c>perk</c> schema family).</summary>
    public const string OssPerks = "oss-perks";

    /// <summary>Ambassador programs dataset (<c>ambassador</c> schema family).</summary>
    public const string AmbassadorPrograms = "ambassador-programs";

    /// <summary>Founder posts dataset (<c>post</c> schema family). The Free plan gets 25 rows.</summary>
    public const string FounderPosts = "founder-posts";

    /// <summary>UGC posts dataset (<c>ugc</c> schema family). The Free plan gets 25 rows.</summary>
    public const string UgcPosts = "ugc-posts";

    /// <summary>Angel investors dataset (<c>angel</c> schema family).</summary>
    public const string AngelInvestors = "angel-investors";
}

/// <summary>
/// Supported export file formats.
/// </summary>
public static class ExportFormats
{
    /// <summary>Comma-separated values export format.</summary>
    public const string Csv = "csv";

    /// <summary>JSON export format.</summary>
    public const string Json = "json";
}

/// <summary>
/// Summary metadata for a dataset returned by <c>GET /v1/datasets</c>.
/// </summary>
public sealed class DatasetSummary
{
    /// <summary>Dataset slug identifier.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>Human-readable dataset title.</summary>
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    /// <summary>Human-readable dataset description.</summary>
    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    /// <summary>Schema family, such as <c>directory</c> or <c>angel</c>. The API can add new ones.</summary>
    [JsonPropertyName("schema_family")]
    public string SchemaFamily { get; init; } = string.Empty;

    /// <summary><c>free</c>, or <c>paid</c> when the Free plan gets only 25 rows of it.</summary>
    [JsonPropertyName("access")]
    public string Access { get; init; } = string.Empty;

    /// <summary>Field names available on rows in this dataset.</summary>
    [JsonPropertyName("fields")]
    public IReadOnlyList<string> Fields { get; init; } = [];

    /// <summary>ISO date when the dataset was last updated.</summary>
    [JsonPropertyName("updated_at")]
    public string UpdatedAt { get; init; } = string.Empty;
}

internal sealed class DatasetsListEnvelope
{
    [JsonPropertyName("datasets")]
    public List<DatasetSummary>? Datasets { get; init; }
}

/// <summary>
/// Schema descriptor for a single dataset field.
/// </summary>
public sealed class FieldDescriptor
{
    /// <summary>Field name.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Field data type.</summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>Allowed enum values, if applicable.</summary>
    [JsonPropertyName("values")]
    public IReadOnlyList<string>? Values { get; init; }

    /// <summary>Field description.</summary>
    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;
}

/// <summary>
/// Detailed schema description for a dataset returned by <c>GET /v1/datasets/{dataset}</c>.
/// </summary>
public sealed class DatasetDescription
{
    /// <summary>Dataset slug identifier.</summary>
    [JsonPropertyName("dataset")]
    public string Dataset { get; init; } = string.Empty;

    /// <summary>Human-readable dataset title.</summary>
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    /// <summary>Human-readable dataset description.</summary>
    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    /// <summary>Schema family, such as <c>directory</c> or <c>angel</c>. The API can add new ones.</summary>
    [JsonPropertyName("schema_family")]
    public string SchemaFamily { get; init; } = string.Empty;

    /// <summary><c>free</c>, or <c>paid</c> when the Free plan gets only 25 rows of it.</summary>
    [JsonPropertyName("access")]
    public string Access { get; init; } = string.Empty;

    /// <summary>ISO date when the dataset was last updated.</summary>
    [JsonPropertyName("updated_at")]
    public string UpdatedAt { get; init; } = string.Empty;

    /// <summary>Detailed descriptors for every field in the dataset.</summary>
    [JsonPropertyName("fields")]
    public IReadOnlyList<FieldDescriptor> Fields { get; init; } = [];
}

/// <summary>
/// Request parameters for querying a dataset via <c>POST /v1/datasets/{dataset}/query</c>.
/// </summary>
public sealed class QueryOptions
{
    /// <summary>Optional key-value filters valid for the dataset's schema family.</summary>
    [JsonPropertyName("filters")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IDictionary<string, object?>? Filters { get; set; }

    /// <summary>Optional sort field supported by the dataset.</summary>
    [JsonPropertyName("sort")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Sort { get; set; }

    /// <summary>Optional page size (1–100).</summary>
    [JsonPropertyName("limit")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Limit { get; set; }

    /// <summary>Optional opaque pagination cursor returned by a previous page.</summary>
    [JsonPropertyName("cursor")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Cursor { get; set; }
}

/// <summary>
/// Paginated query response containing typed rows and an optional next-page cursor.
/// </summary>
/// <typeparam name="TRow">Row type.</typeparam>
public class QueryResponse<TRow>
{
    /// <summary>Rows returned for this page.</summary>
    [JsonPropertyName("rows")]
    public IReadOnlyList<TRow> Rows { get; init; } = [];

    /// <summary>Opaque cursor for fetching the next page, or <see langword="null"/> when no more pages exist.</summary>
    [JsonPropertyName("next_cursor")]
    public string? NextCursor { get; init; }

    /// <summary><see langword="true"/> when the Free plan sees only 25 rows of this dataset.</summary>
    [JsonPropertyName("preview_limited")]
    public bool PreviewLimited { get; init; }
}

/// <summary>
/// Paginated query response containing dynamic <see cref="JsonElement"/> rows.
/// </summary>
public sealed class QueryResponse : QueryResponse<JsonElement>
{
}

/// <summary>
/// Strongly typed row for datasets in the <c>directory</c> schema family.
/// </summary>
public sealed class DirectoryRow
{
    /// <summary>Unique row identifier.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>Directory name.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Directory URL.</summary>
    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;

    /// <summary>Submission URL, if different from the homepage.</summary>
    [JsonPropertyName("submit_url")]
    public string? SubmitUrl { get; init; }

    /// <summary>Dataset slug this row belongs to.</summary>
    [JsonPropertyName("dataset")]
    public string? Dataset { get; init; }

    /// <summary>Directory kind (e.g. <c>github_list</c>, <c>marketplace</c>).</summary>
    [JsonPropertyName("kind")]
    public string? Kind { get; init; }

    /// <summary>Submission mechanism (e.g. <c>pull_request</c>, <c>form</c>).</summary>
    [JsonPropertyName("submit_via")]
    public string? SubmitVia { get; init; }

    /// <summary>Cost model (e.g. <c>free</c>, <c>paid</c>, <c>free_and_paid</c>).</summary>
    [JsonPropertyName("cost")]
    public string? Cost { get; init; }

    /// <summary>Price in USD when paid, if known.</summary>
    [JsonPropertyName("price_usd")]
    public decimal? PriceUsd { get; init; }

    /// <summary>Link rel attribute (e.g. <c>dofollow</c>, <c>nofollow</c>, <c>unknown</c>).</summary>
    [JsonPropertyName("link_rel")]
    public string? LinkRel { get; init; }

    /// <summary>Whether submitting requires an account.</summary>
    [JsonPropertyName("requires_account")]
    public bool? RequiresAccount { get; init; }

    /// <summary>Whether submitting requires a backlink.</summary>
    [JsonPropertyName("requires_backlink")]
    public bool? RequiresBacklink { get; init; }

    /// <summary>Additional submission requirements.</summary>
    [JsonPropertyName("requirements")]
    public string? Requirements { get; init; }

    /// <summary>Verification status (e.g. <c>live</c>).</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>ISO date when this entry was last verified.</summary>
    [JsonPropertyName("last_verified")]
    public string? LastVerified { get; init; }

    /// <summary>Optional notes.</summary>
    [JsonPropertyName("notes")]
    public string? Notes { get; init; }

    /// <summary>Domain rating, if available.</summary>
    [JsonPropertyName("domain_rating")]
    public double? DomainRating { get; init; }

    /// <summary>Estimated monthly visits, if available.</summary>
    [JsonPropertyName("monthly_visits")]
    public long? MonthlyVisits { get; init; }

    /// <summary>Any additional fields returned by the API.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}

/// <summary>
/// Request parameters for creating an export via <c>POST /v1/datasets/{dataset}/export</c>.
/// </summary>
public sealed class ExportOptions
{
    /// <summary>Output file format (<c>csv</c> or <c>json</c>). Defaults to <c>csv</c>.</summary>
    [JsonPropertyName("format")]
    public string Format { get; set; } = ExportFormats.Csv;

    /// <summary>Optional filters to narrow the exported rows.</summary>
    [JsonPropertyName("filters")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IDictionary<string, object?>? Filters { get; set; }
}

/// <summary>
/// Response returned by <c>POST /v1/datasets/{dataset}/export</c>.
/// </summary>
public sealed class ExportResponse
{
    /// <summary>Download URL for the generated export. Works for 15 minutes and 3 downloads.</summary>
    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;

    /// <summary>ISO-8601 timestamp when the export download link expires.</summary>
    [JsonPropertyName("expires_at")]
    public string ExpiresAt { get; init; } = string.Empty;
}

/// <summary>
/// Enabled sign-in providers returned by <c>GET /v1/auth/providers</c>.
/// </summary>
public sealed class AuthProvidersResponse
{
    /// <summary>Whether Email OTP sign-in is enabled.</summary>
    [JsonPropertyName("email_otp")]
    public bool EmailOtp { get; init; }

    /// <summary>Whether Google OAuth sign-in is enabled.</summary>
    [JsonPropertyName("google")]
    public bool Google { get; init; }

    /// <summary>Whether GitHub OAuth sign-in is enabled.</summary>
    [JsonPropertyName("github")]
    public bool Github { get; init; }
}

internal sealed class ApiErrorPayload
{
    [JsonPropertyName("error")]
    public string? Error { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("checkout_url")]
    public string? CheckoutUrl { get; init; }

    [JsonPropertyName("resets_at")]
    public string? ResetsAt { get; init; }
}
