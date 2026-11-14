using AIRecommendation.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ImportMode;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace UnitTest;

/// [REFERENCE]: ImportModeImporterTests
/// [PURPOSE]: Exercises the end-to-end import pipeline for different datasets, verifying CSV parsing and native document extraction.
[TestClass]
public class ImportModeImporterTests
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
    /// [REFERENCE]: SupportCsv_ShouldInsertDocumentIntoDatabase
    /// [PURPOSE]: Verifies that a sample support CSV is correctly parsed and its records are inserted into the database.
    public async Task SupportCsv_ShouldInsertDocumentIntoDatabase()
    {
        var store = new DbStore(ConnStr);
        await store.EnsureSchemaAsync(CancellationToken.None);

        var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");

        await File.WriteAllTextAsync(tempFile,
"QuestionId,URL,combined_for_embedding\r\n" +
"Q1,about:blank,\"Category: Network, Title: WiFi Issue, Problem: No internet, Symptoms: No signal, Causes: Router issue, ResolutionSteps: Restart router,\"", CancellationToken.None);
        var records = SupportCsvImporter.Read(tempFile).ToList();

        foreach (var r in records)
        {
            var doc = new DocumentRow(
                r.Document.DocumentId + "_" + Guid.NewGuid().ToString("N"),
                r.Document.FileName,
                "csv",
                DateTimeOffset.UtcNow,
                r.Document.Url,
                "Support",
                "UserSupport",
                r.Document.ExtractedText
            );

            await store.UpsertDocumentAsync(doc, CancellationToken.None);
        }

        using var verify = new SqlConnection(ConnStr);
        await verify.OpenAsync(CancellationToken.None);

        var cmd = verify.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Documents WHERE SourceDataset = 'UserSupport';";
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(CancellationToken.None));

#pragma warning disable MSTEST0037
        Assert.IsTrue(count >= 1, "Document was not inserted correctly.");
#pragma warning restore MSTEST0037

        File.Delete(tempFile);
    }

    // ============================================================
    // TEST 2: TXT Parser (FIXED EXTENSION ISSUE)
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: TxtParser_ShouldExtractTextCorrectly
    /// [PURPOSE]: Verifies that the text parser correctly extracts content from a standard .txt file.
    public async Task TxtParser_ShouldExtractTextCorrectly()
    {
        // IMPORTANT: Use .txt extension (NOT .tmp)
        var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".txt");
        await File.WriteAllTextAsync(tempFile, "Hello Document Parser", CancellationToken.None);

        var registry = new ParserRegistry();
        var parser = registry.Resolve(".txt");

        Assert.IsNotNull(parser, "TXT parser was not resolved.");

        var text = await parser!.ExtractTextAsync(tempFile);

        Assert.AreEqual("Hello Document Parser", text.Trim(),
            "Extracted text does not match expected value.");
    }

    // ============================================================
    // TEST 3: Movie CSV Importer
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: MovieImporter_ShouldReadCombinedField
    /// [PURPOSE]: Verifies that the movie importer correctly reads and processes the 'combined_for_embedding' field from a CSV.
    public void MovieImporter_ShouldReadCombinedField()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");

        File.WriteAllText(tempFile,
@"MovieId,combined_for_embedding,URL
tt123,Title: Test Movie Description: Great film,about:blank");

        var importer = new MovieCsvImporter();
        var items = importer.Read(tempFile).ToList();

#pragma warning disable MSTEST0037
        Assert.AreEqual(1, items.Count, "Unexpected number of imported items.");
#pragma warning restore MSTEST0037

        Assert.Contains("Test Movie", items[0].Document.ExtractedText!);
    }

    // ============================================================
    // TEST 4: CSV Malformed Header Handling
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: SupportImporter_ShouldHandleMissingColumns
    /// [PURPOSE]: Verifies that the support importer gracefully handles malformed CSVs with missing required columns.
    public void SupportImporter_ShouldHandleMissingColumns()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        File.WriteAllText(tempFile, "WrongCol1,WrongCol2\nValue1,Value2");
        var records = SupportCsvImporter.Read(tempFile).ToList();

        // Should not crash, just return empty text or skip
        Assert.IsEmpty(records, "Should skip rows with missing required columns.");
    }

    // ============================================================
    // TEST 5: Metadata URL Insertion
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: Importer_ShouldRetainUrlMetadata
    /// [PURPOSE]: Verifies that the importer correctly preserves and stores URL metadata from the source CSV.
    public void Importer_ShouldRetainUrlMetadata()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        File.WriteAllText(tempFile, "MovieId,combined_for_embedding,URL\ntt1,Content,https://example.com");

        var importer = new MovieCsvImporter();
        var items = importer.Read(tempFile).ToList();

        Assert.AreEqual("https://example.com", items[0].Document.Url);
    }

    // ============================================================
    // TEST 6: TXT Parser Fallback (No DLL)
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: DocumentParser_ShouldParseTxtWithoutNativeLibs
    /// [PURPOSE]: Verifies that the system can still process basic text files even when native OCR libraries are unavailable.
    public async Task DocumentParser_ShouldParseTxtWithoutNativeLibs()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), "test.txt");
        File.WriteAllText(tempFile, "Pure text content");

        var parser = new DaenetDocumentParser();
        // Since we are in a test env where DLLs might be missing, 
        // this should fall back to File.ReadAllText for .txt
        var text = await parser.ExtractTextAsync(tempFile);

        Assert.AreEqual("Pure text content", text.Trim());
    }
}
