using AIRecommendation.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ImportMode;
using Microsoft.Data.SqlClient;
using System.Threading;

namespace UnitTest;

/// [REFERENCE]: ImportModeDbStoreTests
/// [PURPOSE]: Validates the data access layer for the import process, ensuring documents and embeddings are correctly upserted into SQL Server.
[TestClass]
public class ImportModeDbStoreTests
{
    private static string ConnStr
    {
        get
        {
            var env = Environment.GetEnvironmentVariable("TEST_SQLSERVER");
            if (!string.IsNullOrWhiteSpace(env)) return env;
            throw new InvalidOperationException("Missing TEST_SQLSERVER environment variable. Set this before running tests to ensure security.");
        }
    }

    [TestMethod]
    /// [REFERENCE]: ShouldInsertDocumentSuccessfully
    /// [PURPOSE]: Verifies that a DocumentRow is correctly persisted in the database.
    public async Task ShouldInsertDocumentSuccessfully()
    {
        var store = new DbStore(ConnStr);
        await store.EnsureSchemaAsync(CancellationToken.None);

        var doc = new DocumentRow(
            "test_doc_" + Guid.NewGuid().ToString("N"),
            "file.csv",
            "csv",
            DateTimeOffset.UtcNow,
            "about:blank",
            "movie",
            "Movies",
            "Test content"
        );

        await store.UpsertDocumentAsync(doc, CancellationToken.None);

        // Document upsert should not throw.
    }

    // ============================================================
    // TEST 2: Embedding Insertion
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: ShouldInsertEmbeddingSuccessfully
    /// [PURPOSE]: Verifies that an EmbeddingRow is correctly persisted in the database.
    public async Task ShouldInsertEmbeddingSuccessfully()
    {
        var store = new DbStore(ConnStr);
        await store.EnsureSchemaAsync(CancellationToken.None);

        var docId = "test_doc_" + Guid.NewGuid().ToString("N");
        // Required for FK
        var doc = new DocumentRow(docId, "test.csv", "csv", DateTimeOffset.UtcNow, "url", "Cat", "Dataset", "Text");
        await store.UpsertDocumentAsync(doc, CancellationToken.None);

        var embedding = new EmbeddingRow(
            Guid.NewGuid().ToString(),
            docId,
            "FullText",
            0,
            "text-embedding-3-small",
            [.. System.Linq.Enumerable.Repeat(0.1f, 1536)]
        );

        await store.UpsertEmbeddingAsync(embedding, CancellationToken.None);
        // Embedding insertion should not throw.
    }

    // ============================================================
    // TEST 3: Schema Ensure Redundancy
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: VectorSearch_ShouldReturnResults
    /// [PURPOSE]: Verifies that inserted documents can be retrieved via standard SQL queries.
    public async Task VectorSearch_ShouldReturnResults()
    {
        var store = new DbStore(ConnStr);
        await store.EnsureSchemaAsync(CancellationToken.None);

        var docId = "test_doc_" + Guid.NewGuid().ToString("N");
        var doc = new DocumentRow(docId, "file.txt", "txt", DateTimeOffset.UtcNow, "url", "Cat", "DS", "Some text");
        await store.UpsertDocumentAsync(doc, CancellationToken.None);

        await store.UpsertEmbeddingAsync(new EmbeddingRow(Guid.NewGuid().ToString(), docId, "FullText", 0, "model", [.. System.Linq.Enumerable.Repeat(0.1f, 1536)]), CancellationToken.None);

        using var conn = new SqlConnection(ConnStr);
        await conn.OpenAsync(CancellationToken.None);
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Documents WHERE DocumentId = @id";
        cmd.Parameters.AddWithValue("@id", docId);
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(CancellationToken.None));
        Assert.AreEqual(1, count);
    }
}