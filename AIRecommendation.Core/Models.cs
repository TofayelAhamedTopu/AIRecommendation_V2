namespace AIRecommendation.Core;

/// [REFERENCE]: RecommendationResult
/// [PURPOSE]: Represents a ranked search result returned to the formatter.
public sealed record RecommendationResult(
    string DocumentId,
    string FileName,
    string SourceDataset,
    string Url,
    string? Category,
    double Similarity,
    string BestField
);

/// [REFERENCE]: ChatEntry
/// [PURPOSE]: Represents one chat message in persisted or in-memory history.
public sealed record ChatEntry(string Role, string Content);

/// [REFERENCE]: DocumentRow
/// [PURPOSE]: Represents a document row stored in SQL.
public sealed record DocumentRow(
    string DocumentId,
    string FileName,
    string FileType,
    DateTimeOffset ImportedAtUtc,
    string Url,
    string Category,
    string SourceDataset,
    string? ExtractedText = null,
    string? Language = null,
    string? Country = null,
    string? Genre = null,
    string? Director = null,
    int? Year = null
);

/// [REFERENCE]: EmbeddingRow
/// [PURPOSE]: Represents one embedding row stored in SQL.
public sealed record EmbeddingRow(
    string EmbeddingId,
    string DocumentId,
    string? Field,
    int ChunkIndex,
    string Model,
    float[] Vector
);

/// [REFERENCE]: SearchFilters
/// [PURPOSE]: Carries parsed query filters for exact lookup and semantic retrieval.
public sealed record SearchFilters(
    string? Dataset = null,
    string? Language = null,
    string? Country = null,
    string? Genre = null,
    int? Year = null,
    string? FileType = null,
    string? TitleHint = null,
    string? PersonHint = null,
    bool IsExactLookup = false,
    string ExactLookupKind = "None"
);

/// [REFERENCE]: IEmbeddingModel
/// [PURPOSE]: Defines the embedding API used by recommendation tools.
public interface IEmbeddingModel
{
    string ModelName { get; }

    Task<float[]> CreateAsync(string text, CancellationToken ct);
    Task<List<float[]>> CreateBatchAsync(IEnumerable<string> texts, CancellationToken ct);
    Task<string> ChatAsync(string prompt, CancellationToken ct);
    Task<string> ChatWithHistoryAsync(IEnumerable<(string Role, string Content)> messages, CancellationToken ct);
}

/// [REFERENCE]: AppOptions
/// [PURPOSE]: Root application configuration loaded from appsettings.json.
public sealed class AppOptions
{
    public string DbConnectionString { get; set; } = string.Empty;
    public OpenAIOptions OpenAI { get; set; } = new();
    public int TopN { get; set; } = 3;
    public int ChunkSize { get; set; } = 1000;
    public ImportOptions Import { get; set; } = new();
}

/// [REFERENCE]: OpenAIOptions
/// [PURPOSE]: Holds OpenAI configuration for embeddings and optional chat usage.
public sealed class OpenAIOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string ApiKeyEnvVar { get; set; } = "OPENAI_API_KEY";
    public string BaseUrl { get; set; } = "https://api.openai.com";
    public string Endpoint { get; set; } = "https://api.openai.com/v1";
    public string DeploymentName { get; set; } = "text-embedding-3-small";
    public string EmbeddingModel { get; set; } = "text-embedding-3-small";
    public string ChatModel { get; set; } = "gpt-4o";
    public int EmbeddingDimensions { get; set; } = 1536;
}

/// [REFERENCE]: ImportOptions
/// [PURPOSE]: Stores filesystem paths for the import project datasets.
public sealed class ImportOptions
{
    public string MoviesCsvPath { get; set; } = "data/csv/movies.csv";
    public string SupportCsvPath { get; set; } = "data/csv/support_questions.csv";
    public string DocumentsDirectory { get; set; } = "data/documents";
}