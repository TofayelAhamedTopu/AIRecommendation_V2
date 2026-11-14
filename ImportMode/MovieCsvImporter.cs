using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AIRecommendation.Core;

// Explicit aliases to the CsvHelper NuGet package types.
// "global::" guarantees we always get the package types, even if another
// class named CsvReader / CsvConfiguration exists elsewhere in the solution.
using HelperCsvReader = global::CsvHelper.CsvReader;
using HelperCsvConfiguration = global::CsvHelper.Configuration.CsvConfiguration;
using HelperTrimOptions = global::CsvHelper.Configuration.TrimOptions;

namespace ImportMode;

/// [REFERENCE]: MovieCsvImporter
/// [PURPOSE]: Specialized service for parsing movie CSVs, normalizing metadata, and generating stable IDs for cinema data ingestion.
public sealed class MovieCsvImporter(string sourceDataset = "Movies")
{
    private readonly string _sourceDataset = string.IsNullOrWhiteSpace(sourceDataset) ? "Movies" : sourceDataset.Trim();

    /// [REFERENCE]: Read
    /// [PURPOSE]: Reads, parses, and yields movie records from a source CSV file, performing metadata normalization.
    public IEnumerable<MovieImportItem> Read(string csvPath)
    {
        if (string.IsNullOrWhiteSpace(csvPath))
            throw new ArgumentException("CSV path is required.", nameof(csvPath));
        if (!File.Exists(csvPath))
            throw new FileNotFoundException("CSV file not found.", csvPath);

        using var reader = new StreamReader(csvPath);
        using var csv = CreateCsv(reader);

        csv.Context.RegisterClassMap<MovieCsvMap>();

        foreach (var r in csv.GetRecords<MovieCsvRow>())
        {
            var imdbId = (r.MovieId ?? "").Trim();
            var combined = (r.CombinedForEmbedding ?? "").Trim();
            var url = NormalizeUrl(r.URL);

            // Skip totally empty rows
            if (imdbId.Length == 0 && combined.Length == 0)
                continue;

            // Fallback id if missing
            if (imdbId.Length == 0)
                imdbId = "noid-" + StableIdFromText(combined);

            var documentId = $"movie-{imdbId}";
            var fileName = $"{SafeFile(imdbId)}.csv";

            // DocumentRow.ExtractedText contains the full semantic text for RAG.
            var extractedText = combined;

            // Append explicitly requested data fields (Year, Rating, etc.)
            if (!string.IsNullOrWhiteSpace(r.Year))
                extractedText += $" Year: {r.Year}.";
            if (!string.IsNullOrWhiteSpace(r.IMDbRating))
                extractedText += $" IMDb Rating: {r.IMDbRating}.";
            if (!string.IsNullOrWhiteSpace(r.Runtime))
                extractedText += $" Runtime (mins): {r.Runtime}.";

            // Determine TitleHint for better semantic matching
            var titleHint = ExtractAfterLabel(extractedText, "Title:");

            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["FullText"] = extractedText
            };

            if (!string.IsNullOrWhiteSpace(titleHint))
                fields["TitleHint"] = titleHint;

            var doc = new DocumentRow(
                DocumentId: documentId,
                FileName: fileName,
                FileType: "csv",
                ImportedAtUtc: DateTimeOffset.UtcNow,
                Url: url,
                Category: "movie",
                SourceDataset: _sourceDataset,
                ExtractedText: extractedText
            );

            yield return new MovieImportItem(doc, fields);
        }
    }

    /// [REFERENCE]: CreateCsv
    /// [PURPOSE]: Configures the CsvReader with robust settings (trimming, error ignores).
    private static HelperCsvReader CreateCsv(TextReader reader)
    {
        var cfg = new HelperCsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = HelperTrimOptions.Trim,
            IgnoreBlankLines = true,

            // Be robust in student datasets
            BadDataFound = null,
            MissingFieldFound = null,
            HeaderValidated = null,
            DetectColumnCountChanges = false
        };

        return new HelperCsvReader(reader, cfg);
    }

    /// [REFERENCE]: NormalizeUrl
    /// [PURPOSE]: Ensures blank or null URLs are represented as 'about:blank' for consistency in the database.
    private static string NormalizeUrl(string? url)
    {
        var u = (url ?? "").Trim();
        return u.Length == 0 ? "about:blank" : u;
    }

    /// [REFERENCE]: SafeFile
    /// [PURPOSE]: Cleans invalid file characters to create a cross-platform safe filename.
    private static string SafeFile(string s)
    {
        if (string.IsNullOrWhiteSpace(s))
            return "movie";

        foreach (var c in Path.GetInvalidFileNameChars())
            s = s.Replace(c, '_');

        return s.Trim();
    }

    /// [REFERENCE]: ExtractAfterLabel
    /// [PURPOSE]: Parses specific values from text labels using string-index logic.
    private static string ExtractAfterLabel(string text, string label)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(label))
            return "";

        var idx = text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return "";

        idx += label.Length;

        while (idx < text.Length && char.IsWhiteSpace(text[idx]))
            idx++;

        if (idx >= text.Length) return "";

        var end = text.IndexOf('\n', idx);
        if (end < 0) end = text.Length;

        var line = text[idx..end].Trim();

        // If the line contains another label inline, cut at first known label
        var cut = line.IndexOf("Genre:", StringComparison.OrdinalIgnoreCase);
        if (cut > 0) line = line[..cut].Trim();

        return line;
    }

    /// [REFERENCE]: StableIdFromText
    /// [PURPOSE]: Computes a deterministic hash from text for consistent ID generation.
    private static string StableIdFromText(string text)
    {
        unchecked
        {
            const uint fnvOffset = 2166136261;
            const uint fnvPrime = 16777619;

            uint hash = fnvOffset;
            for (int i = 0; i < text.Length; i++)
            {
                hash ^= text[i];
                hash *= fnvPrime;
            }

            return hash.ToString("x8");
        }
    }
}

/// [REFERENCE]: MovieImportItem
/// [PURPOSE]: Holds the document row and associated field texts for embedding generation.
public sealed record MovieImportItem(
    DocumentRow Document,
    IReadOnlyDictionary<string, string> FieldTexts
);