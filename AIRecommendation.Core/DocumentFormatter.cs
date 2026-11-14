using System.Text;

namespace AIRecommendation.Core;

/// [REFERENCE]: DocumentFormatter
/// [PURPOSE]: Formats recommendation results into rich terminal-friendly structures for different datasets.
public sealed class DocumentFormatter(DbStore store, IEmbeddingModel emb)
{
    private readonly DbStore _store = store;
    private readonly IEmbeddingModel _emb = emb;

    /// [REFERENCE]: HandleSpecificMovieAsync
    /// [PURPOSE]: Formats a movie document into a detailed details block.
    public async Task<string> HandleSpecificMovieAsync(RecommendationResult top, CancellationToken ct)
    {
        var primaryText = await _store.GetDocumentTextAsync(top.DocumentId, ct) ?? string.Empty;
        var title = DocumentExtractor.PickTitleFromDataset(primaryText, top.FileName);

        var genre = DocumentExtractor.ExtractLabelValue(primaryText, "Genre:");
        var runtime = DocumentExtractor.ExtractLabelValue(primaryText, "Runtime (mins):") ?? DocumentExtractor.ExtractLabelValue(primaryText, "Runtime:");
        var director = DocumentExtractor.ExtractLabelValue(primaryText, "Director:");
        var actors = DocumentExtractor.ExtractLabelValue(primaryText, "Actors:");
        var year = DocumentExtractor.ExtractLabelValue(primaryText, "Year:")
                   ?? DocumentExtractor.ExtractLabelValue(primaryText, "Release Date:")
                   ?? DocumentExtractor.ExtractLabelValue(primaryText, "Released:");
        var imdbRating = DocumentExtractor.ExtractLabelValue(primaryText, "IMDb Rating:") ?? DocumentExtractor.ExtractLabelValue(primaryText, "Rating:");
        var language = DocumentExtractor.ExtractLabelValue(primaryText, "Language:");
        var country = DocumentExtractor.ExtractLabelValue(primaryText, "Country:");
        var mood = DocumentExtractor.ExtractLabelValue(primaryText, "Mood:");
        var weather = DocumentExtractor.ExtractLabelValue(primaryText, "Weather:");

        var description =
            DocumentExtractor.PickDescriptionFromDataset(primaryText)
            ?? await _store.GetExactDescriptionAsync(top.DocumentId, ct)
            ?? "No information available in dataset.";

        var sb = new StringBuilder();
        sb.AppendLine("╔══════════════════════════════════════════════════╗");
        sb.AppendLine("║               NextGen_AI MOVIE DETAILS           ║");
        sb.AppendLine("╚══════════════════════════════════════════════════╝");
        sb.AppendLine($"TITLE      : {title}");
        if (!string.IsNullOrWhiteSpace(year)) sb.AppendLine($"RELEASED   : {year}");
        if (!string.IsNullOrWhiteSpace(imdbRating)) sb.AppendLine($"RATING     : {imdbRating}");
        if (!string.IsNullOrWhiteSpace(genre)) sb.AppendLine($"GENRE      : {genre}");
        if (!string.IsNullOrWhiteSpace(language)) sb.AppendLine($"LANGUAGE   : {language}");
        if (!string.IsNullOrWhiteSpace(country)) sb.AppendLine($"COUNTRY    : {country}");
        if (!string.IsNullOrWhiteSpace(runtime)) sb.AppendLine($"RUNTIME    : {runtime} mins");
        if (!string.IsNullOrWhiteSpace(director)) sb.AppendLine($"DIRECTOR   : {director}");
        if (!string.IsNullOrWhiteSpace(mood)) sb.AppendLine($"MOOD       : {mood}");
        if (!string.IsNullOrWhiteSpace(weather)) sb.AppendLine($"WEATHER    : {weather}");
        if (!string.IsNullOrWhiteSpace(actors)) sb.AppendLine($"ACTORS     : {actors}");
        sb.AppendLine("──────────────────────────────────────────────────");
        sb.AppendLine("DESCRIPTION:");
        sb.AppendLine(description);
        sb.AppendLine("──────────────────────────────────────────────────");
        sb.AppendLine($"SOURCE     : {top.FileName}");
        sb.AppendLine($"URL        : {top.Url}");
        sb.AppendLine($"DATASET    : {top.SourceDataset}");
        sb.AppendLine($"SIMILARITY : {top.Similarity:F2}");
        sb.AppendLine("──────────────────────────────────────────────────");
        return sb.ToString();
    }

    /// [REFERENCE]: HandleSupportRecordAsync
    /// [PURPOSE]: Formats a support ticket into a diagnostic report block.
    public async Task<string> HandleSupportRecordAsync(RecommendationResult top, CancellationToken ct)
    {
        var primaryText = await _store.GetDocumentTextAsync(top.DocumentId, ct) ?? string.Empty;
        var title = DocumentExtractor.PickTitleFromDataset(primaryText, top.FileName);

        var category = DocumentExtractor.ExtractLabelValue(primaryText, "Category:");
        var platform = DocumentExtractor.ExtractLabelValue(primaryText, "Platform:");
        var tags = DocumentExtractor.ExtractLabelValue(primaryText, "Tags:");
        var problem = DocumentExtractor.ExtractLabelValue(primaryText, "Problem:");
        var resolution = DocumentExtractor.ExtractLabelValue(primaryText, "Resolution Steps:")
                         ?? DocumentExtractor.ExtractLabelValue(primaryText, "Resolution:");
        var causes = DocumentExtractor.ExtractLabelValue(primaryText, "Causes:");
        var symptoms = DocumentExtractor.ExtractLabelValue(primaryText, "Symptoms:");

        var sb = new StringBuilder();
        sb.AppendLine("╔══════════════════════════════════════════════════╗");
        sb.AppendLine("║           NextGen_AI SUPPORT TICKET              ║");
        sb.AppendLine("╚══════════════════════════════════════════════════╝");
        sb.AppendLine($"TITLE    : {title}");

        var meta = new List<string>();
        if (!string.IsNullOrWhiteSpace(category)) meta.Add($"[{category}]");
        if (!string.IsNullOrWhiteSpace(platform)) meta.Add($"[{platform}]");
        if (meta.Count > 0) sb.AppendLine($"CONTEXT  : {string.Join(" ", meta)}");

        if (!string.IsNullOrWhiteSpace(tags)) sb.AppendLine($"TAGS     : {tags}");

        sb.AppendLine("──────────────────────────────────────────────────");
        sb.AppendLine("ISSUE DESCRIPTION:");
        sb.AppendLine(problem ?? "No description available.");

        if (!string.IsNullOrWhiteSpace(symptoms))
        {
            sb.AppendLine();
            sb.AppendLine("SYMPTOMS:");
            sb.AppendLine(symptoms);
        }

        if (!string.IsNullOrWhiteSpace(causes))
        {
            sb.AppendLine();
            sb.AppendLine("POSSIBLE CAUSES:");
            sb.AppendLine(causes);
        }

        sb.AppendLine("──────────────────────────────────────────────────");
        sb.AppendLine("RESOLUTION STEPS:");
        sb.AppendLine(!string.IsNullOrWhiteSpace(resolution) ? resolution : "No resolution steps found in dataset.");
        sb.AppendLine("──────────────────────────────────────────────────");
        sb.AppendLine($"SOURCE   : {top.FileName}");
        sb.AppendLine($"URL      : {top.Url}");
        sb.AppendLine($"DATASET  : {top.SourceDataset}");
        sb.AppendLine($"SIMILARITY: {top.Similarity:F2}");
        sb.AppendLine("──────────────────────────────────────────────────");

        return sb.ToString();
    }

    /// [REFERENCE]: HandleGeneralDocumentAsync
    /// [PURPOSE]: Uses AI to summarize and extract relevant highlights from a general document.
    public async Task<string> HandleGeneralDocumentAsync(string intentText, RecommendationResult top, CancellationToken ct)
    {
        var docText = await _store.GetDocumentTextAsync(top.DocumentId, ct) ?? "";
        var fileName = top.FileName ?? "Unknown File";
        var extension = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(extension)) extension = "DOCUMENT";
        var title = DocumentExtractor.PickTitleFromDataset(docText, fileName);

        // Analyze document with AI, focused on the user's query
        var analysisPrompt =
$"""
You are an expert document analyst.
The user asked: "{intentText}"
Review the following text from a file named "{fileName}" and focus your analysis on the parts most relevant to the user's query.

Return your analysis in this EXACT format:
INSIGHT: [One-sentence insight about how this document answers the user's query]
HIGHLIGHTS:
- [Key point relevant to the query]
- [Key point relevant to the query]
- [Key point relevant to the query]
RELEVANT CONTENT:
[Extract the exact section from the document that is most relevant to the user's query. Keep the original text — do NOT rephrase.]

Keep the tone professional and concise.

TEXT:
{docText}
""";
        var analysis = await ((OpenAIEmbeddings)_emb).ChatAsync(analysisPrompt, ct);

        var confidence = top.Similarity > 0.70 ? "High Confidence" : top.Similarity > 0.45 ? "Medium Confidence" : "Low Confidence";

        var sb = new StringBuilder();
        sb.AppendLine("╔══════════════════════════════════════════════════╗");
        sb.AppendLine("║       NextGen_AI DOCUMENT SUMMARY REPORT         ║");
        sb.AppendLine("╚══════════════════════════════════════════════════╝");
        sb.AppendLine($"TITLE    : {title}");
        sb.AppendLine($"FILE TYPE: {extension}");
        sb.AppendLine();

        // Parse AI response
        var insight = "";
        var highlights = new List<string>();
        var relevantContent = "";
        var lines = analysis.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        bool capturingHighlights = false;
        bool capturingContent = false;

        foreach (var line in lines)
        {
            if (line.StartsWith("INSIGHT:", StringComparison.OrdinalIgnoreCase))
            {
                insight = line["INSIGHT:".Length..].Trim();
                capturingHighlights = false;
                capturingContent = false;
            }
            else if (line.StartsWith("HIGHLIGHTS:", StringComparison.OrdinalIgnoreCase))
            {
                capturingHighlights = true;
                capturingContent = false;
            }
            else if (line.StartsWith("RELEVANT CONTENT:", StringComparison.OrdinalIgnoreCase))
            {
                capturingHighlights = false;
                capturingContent = true;
            }
            else if (capturingContent)
            {
                relevantContent += line + "\n";
            }
            else if (capturingHighlights)
            {
                var h = line.Trim().TrimStart('-', '•', '*').Trim();
                if (!string.IsNullOrWhiteSpace(h)) highlights.Add(h);
            }
        }

        sb.AppendLine("AI INSIGHT:");
        sb.AppendLine(string.IsNullOrWhiteSpace(insight) ? "No summary available." : insight);
        sb.AppendLine();
        sb.AppendLine("KEY HIGHLIGHTS:");
        if (highlights.Count > 0)
        {
            foreach (var h in highlights.Take(4)) sb.AppendLine($"  * {h}");
        }
        else
        {
            sb.AppendLine("  * Refer to full document for specific details.");
        }

        sb.AppendLine();
        sb.AppendLine("RELEVANT CONTENT:");
        if (!string.IsNullOrWhiteSpace(relevantContent))
        {
            sb.AppendLine(relevantContent.Trim());
        }
        else
        {
            var previewLength = Math.Min(docText.Length, 400);
            var preview = docText[..previewLength].Replace("\n", " ").Replace("\r", " ");
            sb.AppendLine(preview + "...");
        }

        sb.AppendLine("──────────────────────────────────────────────────");
        sb.AppendLine($"SOURCE     : {fileName}");
        sb.AppendLine($"DATASET    : {top.SourceDataset}");
        sb.AppendLine($"SIMILARITY : {top.Similarity:F2} ({confidence})");
        sb.AppendLine("──────────────────────────────────────────────────");

        return sb.ToString();
    }

    /// [REFERENCE]: HandleSpecificFieldAsync
    /// [PURPOSE]: Formats a specific field lookup response.
    public async Task<string> HandleSpecificFieldAsync(string intentText, RecommendationResult top, CancellationToken ct)
    {
        var docText = await _store.GetDocumentTextAsync(top.DocumentId, ct);
        if (string.IsNullOrWhiteSpace(docText))
            return "No information available in dataset.";

        var requestedField = DocumentExtractor.DetectRequestedField(intentText);
        var fieldLabel = requestedField switch
        {
            "Genre" => "Genre:",
            "Director" => "Director:",
            "Actors" => "Actors:",
            "Runtime" => "Runtime:",
            "Year" => "Year:",
            "Language" => "Language:",
            "Country" => "Country:",
            "Description" => "Description:",
            "Mood" => "Mood:",
            "Weather" => "Weather:",
            _ => null
        };

        string? value = null;

        if (requestedField == "Runtime")
        {
            value =
                DocumentExtractor.ExtractLabelValue(docText, "Runtime (mins):") ??
                DocumentExtractor.ExtractLabelValue(docText, "Runtime:") ??
                DocumentExtractor.ExtractLabelValue(docText, "Duration:");
        }
        else if (requestedField == "Rating")
        {
            value =
                DocumentExtractor.ExtractLabelValue(docText, "IMDb Rating:") ??
                DocumentExtractor.ExtractLabelValue(docText, "Rating:") ??
                DocumentExtractor.ExtractLabelValue(docText, "Score:");
        }
        else if (fieldLabel is not null)
        {
            value = DocumentExtractor.ExtractLabelValue(docText, fieldLabel);
            if (string.IsNullOrWhiteSpace(value) && requestedField == "Year")
                value = DocumentExtractor.ExtractLabelValue(docText, "Release Date:") ?? DocumentExtractor.ExtractLabelValue(docText, "Released:");
        }

        if (string.IsNullOrWhiteSpace(value) && requestedField == "Description")
            value = DocumentExtractor.PickDescriptionFromDataset(docText);

        if (string.IsNullOrWhiteSpace(value))
            return "No information available in dataset.";

        return $"{requestedField}: {value}\n[Dataset: {top.SourceDataset} | Similarity: {top.Similarity:F2}]";
    }

    /// [REFERENCE]: FormatRecommendationsAsync
    /// [PURPOSE]: Main entry point for formatting a list of recommendation results.
    public async Task<string> FormatRecommendationsAsync(string intentText, List<RecommendationResult> ranked, CancellationToken ct)
    {
        var sb = new StringBuilder();
        var primary = ranked[0];

        sb.AppendLine("Recommendation Results");
        sb.AppendLine($"Search Intent    : '{intentText}'");
        sb.AppendLine($"Detected Dataset : {primary.SourceDataset}");
        sb.AppendLine("--------------------------------------------------");
        sb.AppendLine();

        string primaryBlock = primary.SourceDataset switch
        {
            "UserSupport" => await HandleSupportRecordAsync(primary, ct),
            "Documents" => await HandleGeneralDocumentAsync(intentText, primary, ct),
            _ => await HandleSpecificMovieAsync(primary, ct)
        };

        sb.AppendLine(primaryBlock.TrimEnd());

        sb.AppendLine();

        var otherHeader = primary.SourceDataset switch
        {
            "Movies" => "Other Relevant Movies",
            "UserSupport" => "Other Relevant Support Tickets",
            _ => "Other Relevant Documents"
        };

        sb.AppendLine(otherHeader);
        sb.AppendLine("--------------------------------------------------");

        var sameDataset = ranked.Skip(1).Where(r => r.SourceDataset == primary.SourceDataset).ToList();

        for (var i = 0; i < sameDataset.Count; i++)
        {
            var row = sameDataset[i];
            var text = await _store.GetDocumentTextAsync(row.DocumentId, ct) ?? string.Empty;
            var title = DocumentExtractor.PickTitleFromDataset(text, row.FileName);

            sb.AppendLine($"[{i + 2}] Similarity : {row.Similarity:F2} (BestField: {row.BestField})");
            sb.AppendLine($"    Title   : {title}");

            if (row.SourceDataset == "Documents")
                sb.AppendLine($"    File    : {Path.GetFileName(string.IsNullOrWhiteSpace(row.Url) ? row.FileName : row.Url)}");
            else
                sb.AppendLine($"    URL     : {row.Url}");

            sb.AppendLine();
        }

        sb.AppendLine("--------------------------------------------------");
        return sb.ToString();
    }
}
