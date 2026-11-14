/// [REFERENCE]: Program
/// [PURPOSE]: Orchestrates the ingestion, chunking, and embedding of various datasets (Movies, Support, Documents) into the database.
using ImportMode;
using AIRecommendation.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;

// ─── Header ───────────────────────────────────────────────────────────────────
string[] banner =
[
    @"  ███╗   ██╗███████╗██╗  ██╗████████╗ ██████╗ ███████╗███╗   ██╗     █████╗ ██╗",
    @"  ████╗  ██║██╔════╝╚██╗██╔╝╚══██╔══╝██╔════╝ ██╔════╝████╗  ██║    ██╔══██╗██║",
    @"  ██╔██╗ ██║█████╗   ╚███╔╝    ██║   ██║  ███╗█████╗  ██╔██╗ ██║    ███████║██║",
    @"  ██║╚██╗██║██╔══╝   ██╔██╗    ██║   ██║   ██║██╔══╝  ██║╚██╗██║    ██╔══██║██║",
    @"  ██║ ╚████║███████╗██╔╝ ██╗   ██║   ╚██████╔╝███████╗██║ ╚████║    ██║  ██║██║",
    @"  ╚═╝  ╚═══╝╚══════╝╚═╝  ╚═╝   ╚═╝    ╚═════╝ ╚══════╝╚═╝  ╚═══╝    ╚═╝  ╚═╝╚═╝",
];

int consoleW = 100;
try { consoleW = Console.WindowWidth; } catch { }

Console.WriteLine();
foreach (var line in banner)
{
    int pad = Math.Max(0, (consoleW - line.Length) / 2);
    Console.WriteLine(new string(' ', pad) + line);
}

string subtitle = "★  AI Recommendation Import System  ★";
{
    int pad = Math.Max(0, (consoleW - subtitle.Length) / 2);
    Console.WriteLine();
    Console.WriteLine(new string(' ', pad) + subtitle);
}
Console.WriteLine();

// ================= CONFIG =================
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var opt = config.Get<AppOptions>() ?? new AppOptions();

// ================= OCR / TESSERACT =================
var baseDir = AppContext.BaseDirectory;
Environment.SetEnvironmentVariable("TESSDATA_PREFIX", baseDir);

// ================= DATABASE INITIALIZATION (Import Mode) =================
// This section ensures the database schema is ready for data ingestion.
/// [REFERENCE]: FindRepoRoot
/// [PURPOSE]: Recursively searches parent directories for the solution marker file.
static string FindRepoRoot(string startDir)
{
    var dir = new DirectoryInfo(startDir);
    while (dir != null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "AIRecommendation.slnx")))
            return dir.FullName;
        dir = dir.Parent;
    }
    throw new DirectoryNotFoundException("Repo root not found (AIRecommendation.slnx missing).");
}

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);

Console.WriteLine();

var finalConnStr = config.GetConnectionString("SqlServer");
if (string.IsNullOrWhiteSpace(finalConnStr))
{
    finalConnStr = Environment.GetEnvironmentVariable("SQLSERVER");
}

if (string.IsNullOrWhiteSpace(finalConnStr))
{
    Console.WriteLine("CRITICAL ERROR: No 'ConnectionStrings:SqlServer' found in appsettings.json or environment variables (SQLSERVER / ConnectionStrings__SqlServer)!");
    return;
}

// ── Create the database itself if it does not exist yet (EnsureSchemaAsync only creates tables) ──
try
{
    await EnsureDatabaseExistsAsync(finalConnStr);
}
catch (SqlException ex)
{
    Console.WriteLine($"CRITICAL ERROR: Could not connect to SQL Server or create the database.");
    Console.WriteLine($"  SQL error {ex.Number}: {ex.Message}");
    Console.WriteLine("  Check the server name in ConnectionStrings:SqlServer and that your login may create databases.");
    return;
}

var store = new DbStore(finalConnStr);
try
{
    await store.EnsureSchemaAsync(CancellationToken.None);
}
catch (SqlException ex)
{
    Console.WriteLine($"CRITICAL ERROR: Could not create the tables.");
    Console.WriteLine($"  SQL error {ex.Number}: {ex.Message}");
    return;
}

Console.WriteLine(store.NativeVectorSupport
    ? "  Database ready (native VECTOR search supported)."
    : "  Database ready (no native VECTOR support: SQL Server 2025 or Azure SQL needed; using in-app cosine fallback).");
Console.WriteLine();

/// [REFERENCE]: EnsureDatabaseExistsAsync
/// [PURPOSE]: Connects to 'master' and creates the database named in Initial Catalog if it is missing.
static async Task EnsureDatabaseExistsAsync(string connStr)
{
    var builder = new SqlConnectionStringBuilder(connStr);
    var dbName = builder.InitialCatalog;
    if (string.IsNullOrWhiteSpace(dbName))
        return; // No database named: the login's default database is used.

    builder.InitialCatalog = "master";

    await using var conn = new SqlConnection(builder.ConnectionString);
    await conn.OpenAsync();

    await using var cmd = conn.CreateCommand();
    cmd.CommandText = $"IF DB_ID(@db) IS NULL CREATE DATABASE [{dbName.Replace("]", "]]")}];";
    cmd.Parameters.AddWithValue("@db", dbName);
    await cmd.ExecuteNonQueryAsync();

    Console.WriteLine($"  Database '{dbName}' is available.");
}

// ================= PATHS =================
var projectRoot = AppContext.BaseDirectory;
var moviesCsv = Path.Combine(projectRoot, opt.Import.MoviesCsvPath);
var supportCsv = Path.Combine(projectRoot, opt.Import.SupportCsvPath);
var documentsDir = Path.Combine(projectRoot, opt.Import.DocumentsDirectory);

// ================= EMBEDDING CLIENT =================
using var http = new HttpClient();
var embeddings = new OpenAIEmbeddings(http, opt.OpenAI);
var chunker = new Chunker();
var movieImporter = new MovieCsvImporter();
// supportImporter is now used statically

// ─── Progress bar helper ──────────────────────────────────────────────────────
/// [REFERENCE]: PrintProgress
/// [PURPOSE]: Formats and displays a consistent visual progress bar in the terminal.
static void PrintProgress(string label, int current, int total)
{
    if (!Console.IsOutputRedirected)
    {
        const int barWidth = 38;
        double pct = total > 0 ? (double)current / total : 0;
        int filled = (int)(barWidth * pct);
        string bar = new string('█', filled) + new string('░', barWidth - filled);
        string line = $"  [{bar}] {pct * 100,3:0}%  ({current}/{total})  {label}";

        int maxLen;
        try { maxLen = Console.WindowWidth > 10 ? Console.WindowWidth - 1 : 120; }
        catch { maxLen = 120; }

        if (line.Length > maxLen) line = line[..maxLen];
        Console.Write("\r" + line.PadRight(maxLen));
    }
    else
    {
        Console.WriteLine($"  ({current}/{total})  {label}");
    }
}

// ─── 1/3  MOVIES ─────────────────────────────────────────────────────────────
int totalMovies = 0, totalSupport = 0, totalDocs = 0;
bool moviesChanged = false, supportChanged = false, docsChanged = false;

if (File.Exists(moviesCsv))
{
    Console.WriteLine("[1/3] MOVIES ──────────────────────────────────────────");
    var movies = movieImporter.Read(moviesCsv).ToList();
    (totalMovies, moviesChanged) = await ImportMoviesDataset1Async(movies, store, chunker, embeddings, opt.ChunkSize);
    if (moviesChanged)
    {
        Console.WriteLine($"  \u2713  {totalMovies} movies imported.");
    }
    else
    {
        Console.WriteLine($"  \u2713  Already up to date.");
    }
    Console.WriteLine();
}
else
{
    Console.WriteLine("[1/3] MOVIES ─── CSV not found, skipped.");
    Console.WriteLine();
}

// ─── 2/3  SUPPORT QUESTIONS ──────────────────────────────────────────────────
if (File.Exists(supportCsv))
{
    Console.WriteLine("[2/3] SUPPORT QUESTIONS ───────────────────────────────");
    var supportItems = SupportCsvImporter.Read(supportCsv).ToList();
    (totalSupport, supportChanged) = await ImportSupportDatasetAsync(supportItems, store, chunker, embeddings, opt.ChunkSize);
    if (supportChanged)
    {
        Console.WriteLine($"  \u2713  {totalSupport} support records imported.");
    }
    else
    {
        Console.WriteLine($"  \u2713  Already up to date.");
    }
    Console.WriteLine();
}
else
{
    Console.WriteLine("[2/3] SUPPORT QUESTIONS ─── CSV not found, skipped.");
    Console.WriteLine();
}

// ─── 3/3  DOCUMENTS ──────────────────────────────────────────────────────────
if (Directory.Exists(documentsDir))
{
    Console.WriteLine("[3/3] DOCUMENTS ────────────────────────────────────────");
    (totalDocs, docsChanged) = await ImportDocumentsDirectoryAsync(documentsDir, store, chunker, embeddings, opt.ChunkSize);
    if (docsChanged)
    {
        Console.WriteLine($"  \u2713  {totalDocs} document(s) imported.");
    }
    else
    {
        Console.WriteLine($"  \u2713  Already up to date.");
    }
    Console.WriteLine();
}
else
{
    Console.WriteLine("[3/3] DOCUMENTS ─── directory not found, skipped.");
    Console.WriteLine();
}

// ─── Summary ─────────────────────────────────────────────────────────────────
bool anyChanged = moviesChanged || supportChanged || docsChanged;
Console.WriteLine("╔══════════════════════════════════════════════════════╗");
if (anyChanged)
    Console.WriteLine("║              Import Complete ✅                       ║");
else
    Console.WriteLine("║         ✅  Database Already Up To Date              ║");
Console.WriteLine("╠══════════════════════════════════════════════════════╣");
Console.WriteLine($"║  Movies        : {totalMovies,5} records                          ║");
Console.WriteLine($"║  Support Q&A   : {totalSupport,5} records                          ║");
Console.WriteLine($"║  Documents     : {totalDocs,5} file(s)                          ║");
Console.WriteLine("╚══════════════════════════════════════════════════════╝");

// =============================================================================
// MOVIES
// =============================================================================
/// [REFERENCE]: ImportMoviesDataset1Async
/// [PURPOSE]: Orchestrates the full import cycle for the Movies dataset.
async Task<(int count, bool changed)> ImportMoviesDataset1Async(
    List<MovieImportItem> movies,
    DbStore store, Chunker chunker, OpenAIEmbeddings embeddings, int chunkSize)
{
    int count = 0;
    int totalRows = movies.Count;
    var uniqueIds = movies.Select(m => m.Document.DocumentId).Distinct().ToList();
    int totalUnique = uniqueIds.Count;
    const int batchSize = 50;

    // ── Cleanup: remove DB records for movies that no longer exist in the CSV ──
    int deleted = await store.DeleteOrphansByDatasetAsync("Movies", uniqueIds, CancellationToken.None);

    // ── Fast-path: if DB count matches unique source count and nothing was deleted, skip ──
    int dbCount = await store.CountDocumentsAsync("Movies", CancellationToken.None);
    if (deleted == 0 && dbCount == totalUnique)
    {
        return (totalUnique, false);
    }

    int total = totalRows; // Keep original total for progress reporting


    for (int i = 0; i < total; i += batchSize)
    {
        var batch = movies.Skip(i).Take(batchSize).ToList();
        var docRows = new List<DocumentRow>();

        // 1. Prepare and Bulk Upsert Documents
        foreach (var item in batch)
        {
            if (string.IsNullOrWhiteSpace(item.Document.ExtractedText)) continue;

            // 🚀 Extract Metadata for live performance
            var txt = item.Document.ExtractedText;
            var doc = item.Document with
            {
                Language = DocumentExtractor.ExtractLabelValue(txt, "Language:"),
                Country = DocumentExtractor.ExtractLabelValue(txt, "Country:"),
                Genre = DocumentExtractor.ExtractLabelValue(txt, "Genre:"),
                Director = DocumentExtractor.ExtractLabelValue(txt, "Director:"),
                Year = int.TryParse(DocumentExtractor.ExtractLabelValue(txt, "Year:"), out var y) ? y : null
            };

            docRows.Add(doc);
        }
        await store.UpsertDocumentsAsync(docRows, CancellationToken.None);

        // 2. Aggregate ALL chunks from the entire batch
        var allChunks = new List<(string DocId, string Field, string Text)>();
        foreach (var item in batch)
        {
            if (string.IsNullOrWhiteSpace(item.Document.ExtractedText)) continue;
            foreach (var kv in item.FieldTexts)
            {
                var field = (kv.Key ?? "").Trim();
                var text = (kv.Value ?? "").Trim();
                if (field.Length == 0 || text.Length == 0) continue;

                var chunks = chunker.ChunkText(text, chunkSize);
                foreach (var c in chunks)
                    allChunks.Add((item.Document.DocumentId, field, c));
            }
        }

        // 3. One Mega-API Call for all chunks in the batch
        if (allChunks.Count > 0)
        {
            var vectors = await embeddings.CreateBatchAsync(allChunks.Select(c => c.Text), CancellationToken.None);
            var embRows = new List<EmbeddingRow>();

            var fieldCounts = new Dictionary<(string DocId, string Field), int>();

            for (int v = 0; v < vectors.Count; v++)
            {
                var (docId, field, _) = allChunks[v];
                var key = (docId, field);
                if (!fieldCounts.ContainsKey(key)) fieldCounts[key] = 0;

                int index = fieldCounts[key]++;

                embRows.Add(new EmbeddingRow(
                    EmbeddingId: $"{docId}:{field}:{index}",
                    DocumentId: docId,
                    Field: field,
                    ChunkIndex: index,
                    Model: embeddings.ModelName,
                    Vector: vectors[v]
                ));
            }
            await store.UpsertEmbeddingsAsync(embRows, CancellationToken.None);
        }

        // 4. Update Progress
        count += batch.Count;
        var lastItem = batch.Last().Document;
        var titleLine = lastItem.ExtractedText?
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(l => l.TrimStart().StartsWith("Title:", StringComparison.OrdinalIgnoreCase));

        var displayName = titleLine != null
            ? titleLine.Replace("Title:", "", StringComparison.OrdinalIgnoreCase).Trim()
            : Path.GetFileNameWithoutExtension(lastItem.FileName);

        PrintProgress(displayName, count, total);
    }

    return (count, true);
}

// =============================================================================
// SUPPORT
// =============================================================================
/// [REFERENCE]: ImportSupportDatasetAsync
/// [PURPOSE]: Orchestrates the full import cycle for the Support Q&A dataset, including data cleaning and vector generation.
async Task<(int count, bool changed)> ImportSupportDatasetAsync(
    List<SupportImportItem> supportItems,
    DbStore store, Chunker chunker, OpenAIEmbeddings embeddings, int chunkSize)
{
    int count = 0;
    int totalRows = supportItems.Count;
    var uniqueIds = supportItems.Select(s => s.Document.DocumentId).Distinct().ToList();
    int totalUnique = uniqueIds.Count;
    const int batchSize = 50;

    // ── Cleanup: remove DB records for support entries no longer in the CSV ──
    int deleted = await store.DeleteOrphansByDatasetAsync("UserSupport", uniqueIds, CancellationToken.None);

    // ── Fast-path: if DB count matches unique source count and nothing was deleted, skip ──
    int dbCount = await store.CountDocumentsAsync("UserSupport", CancellationToken.None);
    if (deleted == 0 && dbCount == totalUnique)
        return (totalUnique, false);

    int total = totalRows;

    for (int i = 0; i < total; i += batchSize)
    {
        var batch = supportItems.Skip(i).Take(batchSize).ToList();
        var docRows = new List<DocumentRow>();

        // 1. Prepare and Bulk Upsert Documents
        foreach (var item in batch)
        {
            if (string.IsNullOrWhiteSpace(item.Document.ExtractedText)) continue;

            // 🚀 Extract Metadata for live performance
            var txt = item.Document.ExtractedText;
            var doc = item.Document with
            {
                Language = DocumentExtractor.ExtractLabelValue(txt, "Language:")
            };

            docRows.Add(doc);
        }
        await store.UpsertDocumentsAsync(docRows, CancellationToken.None);

        // 2. Aggregate ALL chunks from the entire batch
        var allChunks = new List<(string DocId, string Field, string Text)>();
        foreach (var item in batch)
        {
            if (string.IsNullOrWhiteSpace(item.Document.ExtractedText)) continue;
            foreach (var kv in item.FieldTexts)
            {
                var field = (kv.Key ?? "").Trim();
                var text = (kv.Value ?? "").Trim();
                if (field.Length == 0 || text.Length == 0) continue;

                var chunks = chunker.ChunkText(text, chunkSize);
                foreach (var c in chunks)
                    allChunks.Add((item.Document.DocumentId, field, c));
            }
        }

        // 3. One Mega-API Call for all chunks in the batch
        if (allChunks.Count > 0)
        {
            var vectors = await embeddings.CreateBatchAsync(allChunks.Select(c => c.Text), CancellationToken.None);
            var embRows = new List<EmbeddingRow>();

            var fieldCounts = new Dictionary<(string DocId, string Field), int>();

            for (int v = 0; v < vectors.Count; v++)
            {
                var (docId, field, _) = allChunks[v];
                var key = (docId, field);
                if (!fieldCounts.ContainsKey(key)) fieldCounts[key] = 0;

                int index = fieldCounts[key]++;

                embRows.Add(new EmbeddingRow(
                    EmbeddingId: $"{docId}:{field}:{index}",
                    DocumentId: docId,
                    Field: field,
                    ChunkIndex: index,
                    Model: embeddings.ModelName,
                    Vector: vectors[v]
                ));
            }
            await store.UpsertEmbeddingsAsync(embRows, CancellationToken.None);
        }

        // 4. Update Progress
        count += batch.Count;
        var lastEntry = batch.Last();
        var displayName = lastEntry.FieldTexts.TryGetValue("Title", out var t) && !string.IsNullOrWhiteSpace(t)
            ? t
            : lastEntry.Document.FileName;

        PrintProgress(displayName, count, total);
    }

    return (count, true);
}
// =============================================================================
/// [REFERENCE]: ImportDocumentsDirectoryAsync
/// [PURPOSE]: Iterates through a directory to parse and embed various document types.
async Task<(int count, bool changed)> ImportDocumentsDirectoryAsync(
    string docsDir,
    DbStore store, Chunker chunker, OpenAIEmbeddings embeddings, int chunkSize)
{
    int count = 0;
    var registry = new ParserRegistry();
    var allFiles = Directory.GetFiles(docsDir, "*.*", SearchOption.AllDirectories);

    // Filter to only parseable files, excluding temporary Word files (~$) or hidden files (.)
    var files = allFiles
        .Where(f =>
        {
            var name = Path.GetFileName(f);
            var ext = Path.GetExtension(f);
            return !name.StartsWith("~$") && !name.StartsWith('.') && registry.Resolve(ext) != null;
        })
        .ToList();

    int total = files.Count;

    // ── Cleanup: remove DB records for documents no longer in the folder ──
    var liveFileNames = files.Select(f => Path.GetFileName(f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    var docLiveIds = files.Select((f, idx) => $"file:{Path.GetFileName(f)}:{idx + 1}").ToList();
    int deleted = await store.DeleteOrphansByDatasetAsync("Documents", docLiveIds, CancellationToken.None);

    // ── Fast-path: if DB count matches file count and nothing deleted, skip ──
    int dbCount = await store.CountDocumentsAsync("Documents", CancellationToken.None);
    if (deleted == 0 && dbCount == total)
        return (total, false);

    foreach (var filePath in files)
    {
        var ext = Path.GetExtension(filePath);
        var parser = registry.Resolve(ext)!;
        var fileName = Path.GetFileName(filePath);

        string text;
        try { text = await parser.ExtractTextAsync(filePath); }
        catch { continue; }

        if (string.IsNullOrWhiteSpace(text)) continue;

        count++;
        PrintProgress(fileName, count, total);

        var docId = $"file:{fileName}:{count}";
        var docRow = new DocumentRow(
            docId, fileName, ext.TrimStart('.'),
            DateTimeOffset.UtcNow, fileName,
            "Document", "Documents", text);

        await store.UpsertDocumentAsync(docRow, CancellationToken.None);
        await EmbedAndStoreAsync(docId, "FullText", text, chunker, embeddings, store, chunkSize);
    }

    return (count, true);
}

// =============================================================================
// EMBED + STORE
// =============================================================================
/// [REFERENCE]: EmbedAndStoreAsync
/// [PURPOSE]: Handles the chunking, batch vector generation, and database storage for a text field.
async Task EmbedAndStoreAsync(
    string documentId, string field, string text,
    Chunker chunker, OpenAIEmbeddings embeddings, DbStore store, int chunkSize)
{
    var chunks = chunker.ChunkText(text, chunkSize);
    if (chunks.Count == 0) return;

    // 🚀 BATCH FETCH: Get all embeddings in one API call
    var vectors = await embeddings.CreateBatchAsync(chunks, CancellationToken.None);

    for (int i = 0; i < chunks.Count; i++)
    {
        var embRow = new EmbeddingRow(
            EmbeddingId: $"{documentId}:{field}:{i}",
            DocumentId: documentId,
            Field: field,
            ChunkIndex: i,
            Model: embeddings.ModelName,
            Vector: vectors[i]
        );

        await store.UpsertEmbeddingAsync(embRow, CancellationToken.None);
    }
}