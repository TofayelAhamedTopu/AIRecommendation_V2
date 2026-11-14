using Microsoft.Data.SqlClient;
using System.Data;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AIRecommendation.Core;

/// [REFERENCE]: DbStore
/// [PURPOSE]: Handles schema setup, exact lookup, metadata queries, import upserts, and vector-based retrieval.
public sealed class DbStore(string connectionString)
{
    private readonly string _connectionString = connectionString;

    private static readonly IReadOnlyDictionary<string, double> FieldWeights =
        new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["Title"] = 2.0,
            ["TitleHint"] = 1.6,
            ["Description"] = 1.7,
            ["Keywords"] = 1.4,
            ["Actors"] = 1.1,
            ["Mood"] = 1.0,
            ["Weather"] = 0.9,
            ["Genre"] = 1.0,
            ["Director"] = 0.9,
            ["FullText"] = 1.0
        };

    public bool NativeVectorSupport { get; private set; }

    /// [REFERENCE]: EnsureSchemaAsync
    /// [PURPOSE]: Creates base tables, normalizes column types, creates indexes, and enables optional vector support.
    public async Task EnsureSchemaAsync(CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        NativeVectorSupport = await CheckNativeVectorSupportAsync(conn, ct);

        await EnsureDocumentsTableAsync(conn, ct);
        await EnsureEmbeddingsTableAsync(conn, NativeVectorSupport, ct);

        await EnsureColumnAsync(conn, "Embeddings", "Field", "NVARCHAR(200)", ct);
        await EnsureColumnAsync(conn, "Documents", "Language", "NVARCHAR(100)", ct);
        await EnsureColumnAsync(conn, "Documents", "Country", "NVARCHAR(100)", ct);
        await EnsureColumnAsync(conn, "Documents", "Genre", "NVARCHAR(100)", ct);
        await EnsureColumnAsync(conn, "Documents", "Director", "NVARCHAR(200)", ct);
        await EnsureColumnAsync(conn, "Documents", "Year", "INT", ct);

        if (NativeVectorSupport)
            await EnsureVectorNativeColumnAsync(conn, 1536, ct);

        await NormalizeDocumentsSchemaAsync(conn, ct);

        await EnsureIndexAsync(
            conn,
            "IX_Documents_SourceDataset",
            """
CREATE NONCLUSTERED INDEX IX_Documents_SourceDataset
ON dbo.Documents(SourceDataset)
""",
            ct);

        await EnsureIndexAsync(
            conn,
            "IX_Documents_SearchFilters",
            """
CREATE NONCLUSTERED INDEX IX_Documents_SearchFilters
ON dbo.Documents (SourceDataset, Language, Genre, Country, Year, FileType)
INCLUDE (DocumentId, FileName, Url, Category, Director)
""",
            ct);

        await EnsureIndexAsync(
            conn,
            "IX_Embeddings_DocumentId",
            """
CREATE NONCLUSTERED INDEX IX_Embeddings_DocumentId
ON dbo.Embeddings(DocumentId)
""",
            ct);

        await EnsureIndexAsync(
            conn,
            "IX_Embeddings_Field",
            """
CREATE NONCLUSTERED INDEX IX_Embeddings_Field
ON dbo.Embeddings(Field)
""",
            ct);

        await EnsureIndexAsync(
            conn,
            "IX_Embeddings_DocumentId_Field",
            """
CREATE NONCLUSTERED INDEX IX_Embeddings_DocumentId_Field
ON dbo.Embeddings(DocumentId, Field)
INCLUDE (Model)
""",
            ct);

        if (NativeVectorSupport)
            await TryEnsureVectorIndexAsync(conn, ct);
    }

    /// [REFERENCE]: SearchSimilarAsync overload
    /// [PURPOSE]: Searches the requested dataset using parsed filters from the raw user query.
    public async Task<List<RecommendationResult>> SearchSimilarAsync(
        float[] queryVector,
        int topN,
        string dataset,
        string rawQuery,
        CancellationToken ct)
    {
        var filters = AgentRouter.ParseFilters(rawQuery);
        if (string.IsNullOrWhiteSpace(filters.Dataset))
            filters = filters with { Dataset = NormalizeDataset(dataset) };

        if (filters.IsExactLookup)
        {
            var exact = await SearchExactAsync(filters, ct);
            if (exact.Count > 0)
                return exact;
        }

        if (NativeVectorSupport)
        {
            var native = await SearchNativeAsync(queryVector, topN, filters, ct);
            if (native.Count > 0)
                return native;
        }

        return await SearchPrefilteredFallbackAsync(queryVector, topN, filters, ct);
    }

    /// [REFERENCE]: SearchSimilarAsync overload
    /// [PURPOSE]: Searches the dataset when only dataset context is provided.
    public Task<List<RecommendationResult>> SearchSimilarAsync(float[] queryVector, int topN, string dataset, CancellationToken ct)
    {
        return SearchSimilarAsync(queryVector, topN, dataset, dataset, ct);
    }

    /// [REFERENCE]: AnswerExactAsync
    /// [PURPOSE]: Answers exact field lookups like actors, director, year, genre, and description.
    public async Task<string?> AnswerExactAsync(string rawQuery, CancellationToken ct)
    {
        var filters = AgentRouter.ParseFilters(rawQuery);
        if (!filters.IsExactLookup)
            return null;

        var row = await FindBestDocumentByTitleAsync(filters.Dataset, filters.TitleHint ?? filters.PersonHint, filters.FileType, ct);
        if (row is null)
            return null;

        return filters.ExactLookupKind switch
        {
            "Actors" => await GetFieldValueAsync(row.DocumentId, "actors", ct),
            "Director" => row.Director,
            "Runtime" => await GetRuntimeAsync(row.DocumentId, ct),
            "Year" => row.Year?.ToString(),
            "Genre" => row.Genre,
            "Description" => await GetExactDescriptionAsync(row.DocumentId, ct),
            _ => null
        };
    }
    private async Task<string?> GetRuntimeAsync(string documentId, CancellationToken ct)
    {
        var text = await GetDocumentTextAsync(documentId, ct);
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var runtime =
            DocumentExtractor.ExtractLabelValue(text, "Runtime (mins):") ??
            DocumentExtractor.ExtractLabelValue(text, "Runtime:") ??
            DocumentExtractor.ExtractLabelValue(text, "Duration:");

        return string.IsNullOrWhiteSpace(runtime) ? null : runtime;
    }
    /// [REFERENCE]: FindDocumentByMentionAsync
    /// [PURPOSE]: Finds a document explicitly mentioned in the user query.
    public async Task<(string DocumentId, string FileName, string SourceDataset, string? ExtractedText)?> FindDocumentByMentionAsync(string text, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var filters = AgentRouter.ParseFilters(text);
        var title = filters.TitleHint ?? filters.PersonHint;
        if (string.IsNullOrWhiteSpace(title))
            return null;

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
SELECT TOP (1) DocumentId, FileName, SourceDataset, ExtractedText
FROM dbo.Documents
WHERE (@ds IS NULL OR SourceDataset = @ds)
  AND (
        FileName = @title
        OR FileName LIKE '%' + @title + '%'
        OR ExtractedText LIKE '%' + @title + '%'
      )
ORDER BY
    CASE WHEN FileName = @title THEN 0 ELSE 1 END,
    CASE WHEN FileName LIKE @title + '%' THEN 0 ELSE 1 END,
    LEN(FileName)
""";
        cmd.Parameters.AddWithValue("@ds", (object?)NormalizeDataset(filters.Dataset) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@title", title);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
            return null;

        return (
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3)
        );
    }

    /// [REFERENCE]: GetDocumentTextAsync
    /// [PURPOSE]: Returns the stored text for a single document.
    public async Task<string?> GetDocumentTextAsync(string documentId, CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT ExtractedText FROM dbo.Documents WHERE DocumentId = @id";
        cmd.Parameters.AddWithValue("@id", documentId);

        var result = await cmd.ExecuteScalarAsync(ct);
        return result?.ToString();
    }

    /// [REFERENCE]: GetExactDescriptionAsync
    /// [PURPOSE]: Extracts a description-like block from stored document text.
    public async Task<string?> GetExactDescriptionAsync(string documentId, CancellationToken ct)
    {
        var raw = await GetDocumentTextAsync(documentId, ct);
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var text = raw.Replace("\r\n", "\n").Replace("\r", "\n");
        var pattern = @"(?im)^(description|plot|overview|synopsis)\s*:\s*(?<desc>[\s\S]*?)(?=^\s*[A-Za-z][A-Za-z0-9 _/-]*\s*:\s*|\z)";
        var match = Regex.Match(text, pattern);

        if (!match.Success)
            return null;

        var desc = match.Groups["desc"].Value.Trim();
        return string.IsNullOrWhiteSpace(desc) ? null : desc;
    }

    /// [REFERENCE]: CountDocumentsAsync
    /// [PURPOSE]: Counts documents, optionally filtered by dataset.
    public async Task<int> CountDocumentsAsync(string? dataset, CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = string.IsNullOrWhiteSpace(dataset)
            ? "SELECT COUNT(*) FROM dbo.Documents"
            : "SELECT COUNT(*) FROM dbo.Documents WHERE SourceDataset = @ds";

        if (!string.IsNullOrWhiteSpace(dataset))
            cmd.Parameters.AddWithValue("@ds", NormalizeDataset(dataset)!);

        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result ?? 0);
    }

    /// [REFERENCE]: GetDistinctLanguagesAsync
    /// [PURPOSE]: Lists distinct languages from the documents table.
    public Task<List<string>> GetDistinctLanguagesAsync(string? dataset, CancellationToken ct)
    {
        return GetDistinctColumnValuesAsync("Language", dataset, ct);
    }

    /// [REFERENCE]: CountDistinctLanguagesAsync
    /// [PURPOSE]: Counts distinct languages from the documents table.
    public async Task<int> CountDistinctLanguagesAsync(string? dataset, CancellationToken ct)
    {
        var values = await GetDistinctLanguagesAsync(dataset, ct);
        return values.Count;
    }

    /// [REFERENCE]: GetDistinctCountriesAsync
    /// [PURPOSE]: Lists distinct countries from the documents table.
    public Task<List<string>> GetDistinctCountriesAsync(string? dataset, CancellationToken ct)
    {
        return GetDistinctColumnValuesAsync("Country", dataset, ct);
    }

    /// [REFERENCE]: CountDistinctCountriesAsync
    /// [PURPOSE]: Counts distinct countries from the documents table.
    public async Task<int> CountDistinctCountriesAsync(string? dataset, CancellationToken ct)
    {
        var values = await GetDistinctCountriesAsync(dataset, ct);
        return values.Count;
    }

    /// [REFERENCE]: UpsertDocumentAsync
    /// [PURPOSE]: Inserts or updates a single document row.
    public Task UpsertDocumentAsync(DocumentRow doc, CancellationToken ct)
    {
        return UpsertDocumentsAsync([doc], ct);
    }

    /// [REFERENCE]: UpsertDocumentsAsync
    /// [PURPOSE]: Inserts or updates multiple document rows.
    public async Task UpsertDocumentsAsync(List<DocumentRow> docs, CancellationToken ct)
    {
        if (docs is null || docs.Count == 0)
            return;

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        foreach (var doc in docs)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
IF EXISTS (SELECT 1 FROM dbo.Documents WHERE DocumentId = @id)
BEGIN
    UPDATE dbo.Documents
    SET
        FileName = @file,
        FileType = @type,
        ImportedAtUtc = @at,
        Url = @url,
        Category = @cat,
        SourceDataset = @ds,
        ExtractedText = @txt,
        Language = @lang,
        Country = @country,
        Genre = @genre,
        Director = @dir,
        Year = @year
    WHERE DocumentId = @id
END
ELSE
BEGIN
    INSERT INTO dbo.Documents
    (
        DocumentId, FileName, FileType, ImportedAtUtc, Url, Category, SourceDataset,
        ExtractedText, Language, Country, Genre, Director, Year
    )
    VALUES
    (
        @id, @file, @type, @at, @url, @cat, @ds,
        @txt, @lang, @country, @genre, @dir, @year
    )
END
""";

            cmd.Parameters.AddWithValue("@id", doc.DocumentId);
            cmd.Parameters.AddWithValue("@file", doc.FileName);
            cmd.Parameters.AddWithValue("@type", NormalizeFileType(doc.FileType) ?? doc.FileType);
            cmd.Parameters.AddWithValue("@at", doc.ImportedAtUtc == DateTimeOffset.MinValue ? DateTimeOffset.UtcNow.ToString("O") : doc.ImportedAtUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@url", doc.Url ?? string.Empty);
            cmd.Parameters.AddWithValue("@cat", doc.Category ?? string.Empty);
            cmd.Parameters.AddWithValue("@ds", NormalizeDataset(doc.SourceDataset) ?? doc.SourceDataset ?? string.Empty);
            cmd.Parameters.AddWithValue("@txt", (object?)doc.ExtractedText ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@lang", (object?)doc.Language ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@country", (object?)doc.Country ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@genre", (object?)doc.Genre ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@dir", (object?)doc.Director ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@year", (object?)doc.Year ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    /// [REFERENCE]: UpsertEmbeddingAsync
    /// [PURPOSE]: Inserts or updates a single embedding row.
    public Task UpsertEmbeddingAsync(EmbeddingRow emb, CancellationToken ct)
    {
        return UpsertEmbeddingsAsync([emb], ct);
    }

    /// [REFERENCE]: UpsertEmbeddingsAsync
    /// [PURPOSE]: Inserts or updates multiple embedding rows, storing binary, json, and native vector when available.
    public async Task UpsertEmbeddingsAsync(List<EmbeddingRow> embs, CancellationToken ct)
    {
        if (embs is null || embs.Count == 0)
            return;

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        var hasVectorNative = await HasVectorNativeColumnAsync(conn, ct);

        foreach (var emb in embs)
        {
            await using var cmd = conn.CreateCommand();

            var bytes = new byte[emb.Vector.Length * sizeof(float)];
            Buffer.BlockCopy(emb.Vector, 0, bytes, 0, bytes.Length);
            var json = JsonSerializer.Serialize(emb.Vector);

            if (hasVectorNative)
            {
                cmd.CommandText = $"""
IF EXISTS (SELECT 1 FROM dbo.Embeddings WHERE EmbeddingId = @id)
BEGIN
    UPDATE dbo.Embeddings
    SET
        DocumentId = @docId,
        Field = @field,
        ChunkIndex = @idx,
        Model = @model,
        VectorBinary = @vec,
        VectorJson = @json,
        VectorNative = CAST(@json AS VECTOR({emb.Vector.Length}))
    WHERE EmbeddingId = @id
END
ELSE
BEGIN
    INSERT INTO dbo.Embeddings
    (
        EmbeddingId, DocumentId, Field, ChunkIndex, Model, VectorBinary, VectorJson, VectorNative
    )
    VALUES
    (
        @id, @docId, @field, @idx, @model, @vec, @json, CAST(@json AS VECTOR({emb.Vector.Length}))
    )
END
""";
            }
            else
            {
                cmd.CommandText = """
IF EXISTS (SELECT 1 FROM dbo.Embeddings WHERE EmbeddingId = @id)
BEGIN
    UPDATE dbo.Embeddings
    SET
        DocumentId = @docId,
        Field = @field,
        ChunkIndex = @idx,
        Model = @model,
        VectorBinary = @vec,
        VectorJson = @json
    WHERE EmbeddingId = @id
END
ELSE
BEGIN
    INSERT INTO dbo.Embeddings
    (
        EmbeddingId, DocumentId, Field, ChunkIndex, Model, VectorBinary, VectorJson
    )
    VALUES
    (
        @id, @docId, @field, @idx, @model, @vec, @json
    )
END
""";
            }

            cmd.Parameters.AddWithValue("@id", emb.EmbeddingId);
            cmd.Parameters.AddWithValue("@docId", emb.DocumentId);
            cmd.Parameters.AddWithValue("@field", (object?)emb.Field ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@idx", emb.ChunkIndex);
            cmd.Parameters.AddWithValue("@model", emb.Model);
            cmd.Parameters.Add("@vec", SqlDbType.VarBinary, bytes.Length).Value = bytes;
            cmd.Parameters.AddWithValue("@json", json);

            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    /// [REFERENCE]: DeleteOrphansByDatasetAsync
    /// [PURPOSE]: Deletes documents and embeddings for a dataset that are no longer present in the source IDs.
    public async Task<int> DeleteOrphansByDatasetAsync(string dataset, List<string> liveIds, CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();

        if (liveIds is null || liveIds.Count == 0)
        {
            cmd.CommandText = """
DELETE FROM dbo.Embeddings
WHERE DocumentId IN (
    SELECT DocumentId
    FROM dbo.Documents
    WHERE SourceDataset = @ds
);

DELETE FROM dbo.Documents
WHERE SourceDataset = @ds;
""";
            cmd.Parameters.AddWithValue("@ds", NormalizeDataset(dataset) ?? dataset);
            return await cmd.ExecuteNonQueryAsync(ct);
        }

        var idNames = new List<string>(liveIds.Count);
        for (var i = 0; i < liveIds.Count; i++)
        {
            var name = $"@id{i}";
            idNames.Add(name);
            cmd.Parameters.AddWithValue(name, liveIds[i]);
        }

        var idListSql = string.Join(", ", idNames);

        cmd.CommandText = $"""
DELETE FROM dbo.Embeddings
WHERE DocumentId IN
(
    SELECT DocumentId
    FROM dbo.Documents
    WHERE SourceDataset = @ds
      AND DocumentId NOT IN ({idListSql})
);

DELETE FROM dbo.Documents
WHERE SourceDataset = @ds
  AND DocumentId NOT IN ({idListSql});
""";
        cmd.Parameters.AddWithValue("@ds", NormalizeDataset(dataset) ?? dataset);

        return await cmd.ExecuteNonQueryAsync(ct);
    }

    /// [REFERENCE]: SearchExactAsync
    /// [PURPOSE]: Converts an exact title lookup into a recommendation result shape for the formatter.
    private async Task<List<RecommendationResult>> SearchExactAsync(SearchFilters filters, CancellationToken ct)
    {
        var doc = await FindBestDocumentByTitleAsync(filters.Dataset, filters.TitleHint ?? filters.PersonHint, filters.FileType, ct);
        if (doc is null)
            return [];

        return
        [
            new(
                doc.DocumentId,
                doc.FileName,
                doc.SourceDataset,
                doc.Url,
                doc.Category,
                1.0,
                filters.ExactLookupKind)
        ];
    }

    /// [REFERENCE]: SearchNativeAsync
    /// [PURPOSE]: Executes SQL-native vector search over filtered documents.
    private async Task<List<RecommendationResult>> SearchNativeAsync(float[] queryVector, int topN, SearchFilters filters, CancellationToken ct)
    {
        List<RecommendationResult> results = [];

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        var queryJson = JsonSerializer.Serialize(queryVector);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = BuildNativeVectorSql(queryVector.Length);
        cmd.Parameters.AddWithValue("@topN", topN);
        cmd.Parameters.AddWithValue("@query", queryJson);
        AddSearchFilterParameters(cmd, filters);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new RecommendationResult(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetDouble(5),
                reader.GetString(6)));
        }

        return DeduplicateResults(results, topN);
    }

    private async Task<List<RecommendationResult>> SearchPrefilteredFallbackAsync(float[] queryVector, int topN, SearchFilters filters, CancellationToken ct)
    {
        var candidates = await LoadEmbeddingsByFiltersAsync(filters, 1000, ct);
        if (candidates.Count == 0)
            return [];

        return [.. RankDocuments(candidates, queryVector).Take(topN)];
    }

    /// [REFERENCE]: LoadEmbeddingsByFiltersAsync
    /// [PURPOSE]: Loads a bounded candidate set after SQL-side filtering.
    private async Task<List<(string DocumentId, string FileName, string Url, string Category, string SourceDataset, string Field, float[] Vector)>> LoadEmbeddingsByFiltersAsync(
        SearchFilters filters,
        int maxRows,
        CancellationToken ct)
    {
        List<(string DocumentId, string FileName, string Url, string Category, string SourceDataset, string Field, float[] Vector)> list = [];

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = BuildPrefilterSql(maxRows);
        AddSearchFilterParameters(cmd, filters);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var vector = ReadVector(reader, 6, 7);
            if (vector.Length == 0)
                continue;

            list.Add((
                reader.GetString(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                vector));
        }

        return list;
    }

    /// [REFERENCE]: RankDocuments
    /// [PURPOSE]: Aggregates per-field cosine scores into a final per-document ranking.
    private static IEnumerable<RecommendationResult> RankDocuments(
        IEnumerable<(string DocumentId, string FileName, string Url, string Category, string SourceDataset, string Field, float[] Vector)> all,
        float[] queryVector)
    {
        Dictionary<string, DocAgg> perDoc = new(StringComparer.OrdinalIgnoreCase);

        foreach (var (docId, fileName, url, category, sourceDataset, field, vector) in all)
        {
            if (vector.Length != queryVector.Length)
                continue;

            var sim = CosineSimilarity.Compute(queryVector, vector);

            if (!perDoc.TryGetValue(docId, out var agg))
            {
                agg = new DocAgg(docId, fileName, sourceDataset, url, category);
                perDoc[docId] = agg;
            }

            agg.Observe(field, sim);
        }

        foreach (var agg in perDoc.Values)
            agg.FinalizeScore(FieldWeights);

        return perDoc.Values
            .OrderByDescending(x => x.Score)
            .Select(x => new RecommendationResult(
                x.DocumentId,
                x.FileName,
                x.SourceDataset,
                x.Url,
                x.Category,
                x.Score,
                x.BestField));
    }

    /// [REFERENCE]: FindBestDocumentByTitleAsync
    /// [PURPOSE]: Finds the best matching document for an explicit title/file mention.
    private async Task<DocumentRow?> FindBestDocumentByTitleAsync(string? dataset, string? titleHint, string? fileType, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(titleHint))
            return null;

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
SELECT TOP (1)
    DocumentId, FileName, FileType, ImportedAtUtc, Url, ISNULL(Category, ''),
    SourceDataset, ExtractedText, Language, Country, Genre, Director, Year
FROM dbo.Documents
WHERE (@ds IS NULL OR SourceDataset = @ds)
  AND (@ft IS NULL OR FileType = @ft)
  AND (
        FileName = @title
        OR FileName LIKE '%' + @title + '%'
        OR ExtractedText LIKE '%' + @title + '%'
      )
ORDER BY
    CASE WHEN FileName = @title THEN 0 ELSE 1 END,
    CASE WHEN FileName LIKE @title + '%' THEN 0 ELSE 1 END,
    LEN(FileName)
""";
        cmd.Parameters.AddWithValue("@ds", (object?)NormalizeDataset(dataset) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ft", (object?)NormalizeFileType(fileType) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@title", titleHint);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
            return null;

        var importedAt = reader.IsDBNull(3)
            ? DateTimeOffset.MinValue
            : ParseImportedAt(reader.GetValue(3));

        return new DocumentRow(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            importedAt,
            reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
            reader.GetString(5),
            reader.GetString(6),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8),
            reader.IsDBNull(9) ? null : reader.GetString(9),
            reader.IsDBNull(10) ? null : reader.GetString(10),
            reader.IsDBNull(11) ? null : reader.GetString(11),
            reader.IsDBNull(12) ? null : reader.GetInt32(12));
    }

    /// [REFERENCE]: GetFieldValueAsync
    /// [PURPOSE]: Extracts a single labeled field value from stored document text.
    private async Task<string?> GetFieldValueAsync(string documentId, string fieldName, CancellationToken ct)
    {
        var text = await GetDocumentTextAsync(documentId, ct);
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var pattern = $@"(?im)^{Regex.Escape(fieldName)}\s*:\s*(?<value>.+)$";
        var match = Regex.Match(text, pattern);
        if (match.Success)
            return match.Groups["value"].Value.Trim();

        return null;
    }

    /// [REFERENCE]: GetDistinctColumnValuesAsync
    /// [PURPOSE]: Lists distinct non-empty values for a requested document metadata column.
    private async Task<List<string>> GetDistinctColumnValuesAsync(string columnName, string? dataset, CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"""
SELECT DISTINCT {columnName}
FROM dbo.Documents
WHERE {columnName} IS NOT NULL
  AND LTRIM(RTRIM({columnName})) <> ''
  AND (@ds IS NULL OR SourceDataset = @ds)
ORDER BY {columnName}
""";
        cmd.Parameters.AddWithValue("@ds", (object?)NormalizeDataset(dataset) ?? DBNull.Value);

        List<string> list = [];
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(reader.GetString(0));

        return list;
    }

    /// [REFERENCE]: BuildNativeVectorSql
    /// [PURPOSE]: Builds the SQL query used for native vector search with metadata filters.
    private static string BuildNativeVectorSql(int dimensions)
    {
        var sb = new StringBuilder();
        sb.AppendLine("WITH Ranked AS (");
        sb.AppendLine("    SELECT");
        sb.AppendLine("        d.DocumentId,");
        sb.AppendLine("        d.FileName,");
        sb.AppendLine("        d.SourceDataset,");
        sb.AppendLine("        d.Url,");
        sb.AppendLine("        d.Category,");
        sb.AppendLine($"        1.0 - VECTOR_DISTANCE('cosine', e.VectorNative, CAST(@query AS VECTOR({dimensions}))) AS Similarity,");
        sb.AppendLine("        ISNULL(e.Field, 'FullText') AS BestField,");
        sb.AppendLine("        ROW_NUMBER() OVER (PARTITION BY d.DocumentId ORDER BY VECTOR_DISTANCE('cosine', e.VectorNative, CAST(@query AS VECTOR(" + dimensions + ")))) AS rn");
        sb.AppendLine("    FROM dbo.Embeddings e");
        sb.AppendLine("    JOIN dbo.Documents d ON d.DocumentId = e.DocumentId");
        sb.AppendLine("    WHERE e.VectorNative IS NOT NULL");
        sb.AppendLine("      AND (@ds IS NULL OR d.SourceDataset = @ds)");
        sb.AppendLine("      AND (@lang IS NULL OR d.Language = @lang)");
        sb.AppendLine("      AND (@country IS NULL OR d.Country = @country)");
        sb.AppendLine("      AND (@genre IS NULL OR d.Genre LIKE '%' + @genre + '%')");
        sb.AppendLine("      AND (@year IS NULL OR d.Year = @year)");
        sb.AppendLine("      AND (@fileType IS NULL OR d.FileType = @fileType)");
        sb.AppendLine("      AND (@titleHint IS NULL OR d.FileName LIKE '%' + @titleHint + '%' OR d.ExtractedText LIKE '%' + @titleHint + '%')");
        sb.AppendLine(")");
        sb.AppendLine("SELECT TOP (@topN)");
        sb.AppendLine("    DocumentId, FileName, SourceDataset, Url, Category, Similarity, BestField");
        sb.AppendLine("FROM Ranked");
        sb.AppendLine("WHERE rn = 1");
        sb.AppendLine("ORDER BY Similarity DESC");

        return sb.ToString();
    }

    /// [REFERENCE]: BuildPrefilterSql
    /// [PURPOSE]: Builds the fallback SQL query used before in-memory reranking.
    private static string BuildPrefilterSql(int maxRows)
    {
        return $"""
SELECT TOP ({maxRows})
    d.DocumentId,
    d.FileName,
    d.Url,
    ISNULL(d.Category, ''),
    d.SourceDataset,
    ISNULL(e.Field, 'FullText'),
    e.VectorBinary,
    e.VectorJson
FROM dbo.Embeddings e
JOIN dbo.Documents d ON d.DocumentId = e.DocumentId
WHERE (@ds IS NULL OR d.SourceDataset = @ds)
  AND (@lang IS NULL OR d.Language = @lang)
  AND (@country IS NULL OR d.Country = @country)
  AND (@genre IS NULL OR d.Genre LIKE '%' + @genre + '%')
  AND (@year IS NULL OR d.Year = @year)
  AND (@fileType IS NULL OR d.FileType = @fileType)
  AND (@titleHint IS NULL OR d.FileName LIKE '%' + @titleHint + '%' OR d.ExtractedText LIKE '%' + @titleHint + '%')
ORDER BY d.DocumentId, e.ChunkIndex
""";
    }

    /// [REFERENCE]: AddSearchFilterParameters
    /// [PURPOSE]: Adds normalized filter values to a search command.
    private static void AddSearchFilterParameters(SqlCommand cmd, SearchFilters filters)
    {
        cmd.Parameters.AddWithValue("@ds", (object?)NormalizeDataset(filters.Dataset) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@lang", (object?)filters.Language ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@country", (object?)filters.Country ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@genre", (object?)filters.Genre ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@year", (object?)filters.Year ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@fileType", (object?)NormalizeFileType(filters.FileType) ?? DBNull.Value);

        var titleHintValue = (object?)(filters.TitleHint ?? filters.PersonHint) ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@titleHint", titleHintValue);
    }

    /// [REFERENCE]: ReadVector
    /// [PURPOSE]: Reads a vector from binary storage first, then JSON if needed.
    private static float[] ReadVector(SqlDataReader reader, int binaryOrdinal, int jsonOrdinal)
    {
        if (!reader.IsDBNull(binaryOrdinal))
        {
            var bytes = (byte[])reader[binaryOrdinal];
            var vector = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, vector, 0, bytes.Length);
            return vector;
        }

        if (!reader.IsDBNull(jsonOrdinal))
            return JsonSerializer.Deserialize<float[]>(reader.GetString(jsonOrdinal)) ?? [];

        return [];
    }

    /// [REFERENCE]: DeduplicateResults
    /// [PURPOSE]: Deduplicates native search rows by document while keeping the highest similarity.
    private static List<RecommendationResult> DeduplicateResults(List<RecommendationResult> results, int topN)
    {
        return [.. results
            .GroupBy(x => x.DocumentId, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(x => x.Similarity).First())
            .OrderByDescending(x => x.Similarity)
            .Take(topN)];
    }

    /// [REFERENCE]: ParseImportedAt
    /// [PURPOSE]: Safely converts the ImportedAtUtc value to DateTimeOffset for document models.
    private static DateTimeOffset ParseImportedAt(object value)
    {
        return value switch
        {
            DateTimeOffset dto => dto,
            DateTime dt => new DateTimeOffset(dt),
            string s when DateTimeOffset.TryParse(s, out var parsed) => parsed,
            _ => DateTimeOffset.MinValue
        };
    }

    /// [REFERENCE]: NormalizeDataset
    /// [PURPOSE]: Normalizes dataset aliases to the values stored in SQL.
    private static string? NormalizeDataset(string? dataset)
    {
        if (string.IsNullOrWhiteSpace(dataset))
            return null;

        return dataset.Trim().ToLowerInvariant() switch
        {
            "movies" => "Movies",
            "support" => "UserSupport",
            "usersupport" => "UserSupport",
            "documents" => "Documents",
            _ => dataset
        };
    }

    /// [REFERENCE]: NormalizeFileType
    /// [PURPOSE]: Normalizes file type aliases to likely SQL values.
    private static string? NormalizeFileType(string? fileType)
    {
        if (string.IsNullOrWhiteSpace(fileType))
            return null;

        return fileType.Trim().TrimStart('.').ToLowerInvariant() switch
        {
            "text" => "txt",
            "word" => "docx",
            var v => v
        };
    }

    /// [REFERENCE]: EnsureColumnAsync
    /// [PURPOSE]: Adds a missing nullable column during startup if needed.
    private static async Task EnsureColumnAsync(SqlConnection conn, string tableName, string columnName, string sqlType, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
IF OBJECT_ID(N'dbo.' + @tableName, 'U') IS NOT NULL
AND COL_LENGTH('dbo.' + @tableName, @columnName) IS NULL
BEGIN
    DECLARE @sql NVARCHAR(MAX) =
        N'ALTER TABLE dbo.' + QUOTENAME(@tableName) +
        N' ADD ' + QUOTENAME(@columnName) + N' ' + @sqlType + N' NULL';
    EXEC sp_executesql @sql;
END
""";
        cmd.Parameters.AddWithValue("@tableName", tableName);
        cmd.Parameters.AddWithValue("@columnName", columnName);
        cmd.Parameters.AddWithValue("@sqlType", sqlType);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// [REFERENCE]: EnsureDocumentsTableAsync
    /// [PURPOSE]: Creates the Documents table if it does not already exist using index-safe column types.
    private static async Task EnsureDocumentsTableAsync(SqlConnection conn, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
IF OBJECT_ID('dbo.Documents', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Documents
    (
        DocumentId NVARCHAR(200) NOT NULL PRIMARY KEY,
        FileName NVARCHAR(500) NOT NULL,
        FileType NVARCHAR(20) NOT NULL,
        ImportedAtUtc NVARCHAR(50) NOT NULL,
        Url NVARCHAR(2000) NOT NULL,
        Category NVARCHAR(200) NULL,
        SourceDataset NVARCHAR(200) NOT NULL,
        ExtractedText NVARCHAR(MAX) NOT NULL,
        Language NVARCHAR(100) NULL,
        Country NVARCHAR(100) NULL,
        Genre NVARCHAR(100) NULL,
        Director NVARCHAR(200) NULL,
        Year INT NULL
    );
END
""";
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// [REFERENCE]: EnsureEmbeddingsTableAsync
    /// [PURPOSE]: Creates the Embeddings table if it does not already exist.
    private static async Task EnsureEmbeddingsTableAsync(SqlConnection conn, bool vectorSupported, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();

        if (vectorSupported)
        {
            cmd.CommandText = """
IF OBJECT_ID('dbo.Embeddings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Embeddings
    (
        EmbeddingId NVARCHAR(200) NOT NULL PRIMARY KEY,
        DocumentId NVARCHAR(200) NOT NULL,
        Field NVARCHAR(200) NULL,
        ChunkIndex INT NOT NULL,
        Model NVARCHAR(200) NOT NULL,
        VectorJson NVARCHAR(MAX) NOT NULL,
        VectorBinary VARBINARY(MAX) NOT NULL,
        VectorNative VECTOR(1536, FLOAT32) NULL,
        CONSTRAINT FK_Embeddings_Documents
            FOREIGN KEY (DocumentId) REFERENCES dbo.Documents(DocumentId)
            ON DELETE CASCADE
    );
END
""";
        }
        else
        {
            cmd.CommandText = """
IF OBJECT_ID('dbo.Embeddings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Embeddings
    (
        EmbeddingId NVARCHAR(200) NOT NULL PRIMARY KEY,
        DocumentId NVARCHAR(200) NOT NULL,
        Field NVARCHAR(200) NULL,
        ChunkIndex INT NOT NULL,
        Model NVARCHAR(200) NOT NULL,
        VectorJson NVARCHAR(MAX) NOT NULL,
        VectorBinary VARBINARY(MAX) NOT NULL,
        CONSTRAINT FK_Embeddings_Documents
            FOREIGN KEY (DocumentId) REFERENCES dbo.Documents(DocumentId)
            ON DELETE CASCADE
    );
END
""";
        }

        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// [REFERENCE]: EnsureVectorNativeColumnAsync
    /// [PURPOSE]: Adds the VectorNative column when vector support is available and the column is missing.
    private static async Task EnsureVectorNativeColumnAsync(SqlConnection conn, int dimensions, CancellationToken ct)
    {
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
IF OBJECT_ID('dbo.Embeddings', 'U') IS NOT NULL
AND COL_LENGTH('dbo.Embeddings', 'VectorNative') IS NULL
BEGIN
    ALTER TABLE dbo.Embeddings ADD VectorNative VECTOR({dimensions}, FLOAT32) NULL;
END
""";
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch
        {
        }
    }

    /// [REFERENCE]: NormalizeDocumentsSchemaAsync
    /// [PURPOSE]: Fixes existing old schemas so index creation succeeds on SQL Server and Azure SQL.
    private static async Task NormalizeDocumentsSchemaAsync(SqlConnection conn, CancellationToken ct)
    {
        var commands = new[]
        {
            "ALTER TABLE dbo.Documents ALTER COLUMN FileName NVARCHAR(500) NOT NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN FileType NVARCHAR(20) NOT NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN ImportedAtUtc NVARCHAR(50) NOT NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN Url NVARCHAR(2000) NOT NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN Category NVARCHAR(200) NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN SourceDataset NVARCHAR(200) NOT NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN Language NVARCHAR(100) NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN Country NVARCHAR(100) NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN Genre NVARCHAR(100) NULL;",
            "ALTER TABLE dbo.Documents ALTER COLUMN Director NVARCHAR(200) NULL;"
        };

        foreach (var sql in commands)
        {
            try
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync(ct);
            }
            catch
            {
            }
        }
    }

    /// [REFERENCE]: EnsureIndexAsync
    /// [PURPOSE]: Creates an index once without failing repeated startups.
    private static async Task EnsureIndexAsync(SqlConnection conn, string indexName, string createSql, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = @indexName
)
BEGIN
    EXEC (@createSql)
END
""";
        cmd.Parameters.AddWithValue("@indexName", indexName);
        cmd.Parameters.AddWithValue("@createSql", createSql);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// [REFERENCE]: TryEnsureVectorIndexAsync
    /// [PURPOSE]: Creates the vector index when supported by the target SQL environment.
    private static async Task TryEnsureVectorIndexAsync(SqlConnection conn, CancellationToken ct)
    {
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
IF COL_LENGTH('dbo.Embeddings', 'VectorNative') IS NOT NULL
AND NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Embeddings_VectorNative'
)
BEGIN
    CREATE VECTOR INDEX IX_Embeddings_VectorNative
    ON dbo.Embeddings(VectorNative)
    WITH (DISTANCE_METRIC = COSINE);
END
""";
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch
        {
        }
    }

    /// [REFERENCE]: CheckNativeVectorSupportAsync
    /// [PURPOSE]: Detects whether the database supports native vector functions.
    private static async Task<bool> CheckNativeVectorSupportAsync(SqlConnection conn, CancellationToken ct)
    {
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
SELECT TOP 1
    VECTOR_DISTANCE('cosine', CAST('[0.0,0.0]' AS VECTOR(2)), CAST('[0.0,0.0]' AS VECTOR(2)))
""";
            await cmd.ExecuteScalarAsync(ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// [REFERENCE]: HasVectorNativeColumnAsync
    /// [PURPOSE]: Detects whether the Embeddings table currently has the VectorNative column.
    private static async Task<bool> HasVectorNativeColumnAsync(SqlConnection conn, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
SELECT CASE
    WHEN COL_LENGTH('dbo.Embeddings', 'VectorNative') IS NOT NULL THEN 1
    ELSE 0
END
""";

        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result) == 1;
    }

    /// [REFERENCE]: DocAgg
    /// [PURPOSE]: Aggregates similarity scores across multiple fields for a single document.
    private sealed class DocAgg(string documentId, string fileName, string sourceDataset, string url, string? category)
    {
        private readonly Dictionary<string, double> _maxByField = new(StringComparer.OrdinalIgnoreCase);

        public string DocumentId { get; } = documentId;
        public string FileName { get; } = fileName;
        public string SourceDataset { get; } = sourceDataset;
        public string Url { get; } = url;
        public string? Category { get; } = category;
        public double Score { get; private set; }
        public string BestField { get; private set; } = "FullText";

        /// [REFERENCE]: Observe
        /// [PURPOSE]: Records a similarity score for a specific field.
        public void Observe(string field, double sim)
        {
            var key = string.IsNullOrWhiteSpace(field) ? "FullText" : field.Trim();
            if (!_maxByField.TryGetValue(key, out var old) || sim > old)
                _maxByField[key] = sim;
        }

        /// [REFERENCE]: FinalizeScore
        /// [PURPOSE]: Calculates the final weighted similarity score for the document.
        public void FinalizeScore(IReadOnlyDictionary<string, double> weights)
        {
            double weightedSum = 0;
            double totalWeight = 0;
            double bestSimilarity = double.MinValue;
            var bestField = "FullText";

            foreach (var item in _maxByField)
            {
                if (item.Value > bestSimilarity)
                {
                    bestSimilarity = item.Value;
                    bestField = item.Key;
                }

                var weight = weights.TryGetValue(item.Key, out var found) ? found : 1.0;
                weightedSum += item.Value * weight;
                totalWeight += weight;
            }

            Score = totalWeight == 0 ? 0 : weightedSum / totalWeight;
            BestField = bestField;
        }
    }
}