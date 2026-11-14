using CsvHelper;
using System.Globalization;
using System.Text.RegularExpressions;
using AIRecommendation.Core;

namespace ImportMode;

/// [REFERENCE]: SupportCsvImporter
/// [PURPOSE]: Handles the ingestion and parsing of User Support CSV data into vector-ready documents.
public sealed class SupportCsvImporter
{
    /// [REFERENCE]: Read
    /// [PURPOSE]: Processes the CSV records and parses them into structured SupportImportItems for database ingestion.
    public static IEnumerable<SupportImportItem> Read(string csvPath)
    {
        using var reader = new StreamReader(csvPath);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        IEnumerable<SupportCsvRow>? records = null;
        try
        {
            records = [.. csv.GetRecords<SupportCsvRow>()];
        }
        catch (HeaderValidationException)
        {
            yield break;
        }

        foreach (var r in records)
        {
            // Parse all fields from the combined_for_embedding text
            var combined = r.CombinedForEmbedding ?? "";

            var category = ExtractField(combined, "Category") ?? "";
            var title = ExtractField(combined, "Title") ?? "";
            var problem = ExtractField(combined, "Problem") ?? "";
            var symptoms = ExtractField(combined, "Symptoms") ?? "";
            var causes = ExtractField(combined, "Causes") ?? "";
            var resolution = ExtractField(combined, "ResolutionSteps") ?? "";
            var tags = ExtractField(combined, "Tags") ?? "";
            var platform = ExtractField(combined, "Platform") ?? "";

            // Build the formatted extracted text for the agent to use
            var text = $"""
Category: {category}
Platform: {platform}
Title: {title}
Tags: {tags}

Problem:
{problem}

Symptoms:
{symptoms}

Causes:
{causes}

Resolution Steps:
{resolution}
""".Trim();

            var id = string.IsNullOrWhiteSpace(r.QuestionId) ? Guid.NewGuid().ToString("N") : r.QuestionId.Trim();
            var docId = $"support-{id}";
            var url = string.IsNullOrWhiteSpace(r.URL) ? "about:blank" : r.URL.Trim();
            var fileName = $"support-{id}.csv";

            var doc = new DocumentRow(
                DocumentId: docId,
                FileName: fileName,
                FileType: "csv",
                ImportedAtUtc: DateTimeOffset.UtcNow,
                Url: url,
                Category: "Support",
                SourceDataset: "UserSupport",
                ExtractedText: text
            );

            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["FullText"] = text,
                ["Title"] = title,
                ["Problem"] = problem,
                ["Symptoms"] = symptoms,
                ["Causes"] = causes,
                ["ResolutionSteps"] = resolution,
                ["Tags"] = tags
            };

            yield return new SupportImportItem(doc, fields);
        }
    }

    /// [REFERENCE]: ExtractField
    /// [PURPOSE]: Extracts labeled values (e.g., 'Problem:') from a combined text field using flexible regex matching.
    private static string? ExtractField(string combined, string key)
    {
        // Match "Key: value" up to the next recognizable "Key:" label or end
        var pattern = $@"{Regex.Escape(key)}:\s*(?<val>.*?)(?=,\s*[A-Za-z]+:|$)";
        var match = Regex.Match(combined, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (!match.Success) return null;

        var val = match.Groups["val"].Value.Trim().TrimEnd(',').Trim();
        return string.IsNullOrWhiteSpace(val) ? null : val;
    }
}

/// [REFERENCE]: SupportImportItem
/// [PURPOSE]: Holds the document row and associated field texts for embedding generation.
public sealed record SupportImportItem(
    DocumentRow Document,
    IReadOnlyDictionary<string, string> FieldTexts
);
