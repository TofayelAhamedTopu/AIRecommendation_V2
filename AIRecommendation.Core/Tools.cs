
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AIRecommendation.Core;

/// [REFERENCE]: ITool
/// [PURPOSE]: Defines the common execution contract for tools.
public interface ITool
{
    string Name { get; }
    Task<string> ExecuteAsync(string intentText, IEnumerable<ChatEntry>? history, CancellationToken ct);
}

/// [REFERENCE]: GreetingTool
/// [PURPOSE]: Returns the static greeting shown to the user.
public sealed class GreetingTool : ITool
{
    public string Name => "Greeting";

    /// [REFERENCE]: ExecuteAsync
    /// [PURPOSE]: Returns a hardcoded greeting message matching the terminal output.
    public Task<string> ExecuteAsync(string intentText, IEnumerable<ChatEntry>? history, CancellationToken ct)
    {
        return Task.FromResult(
@"Hello
I am NextGen_AI – your intelligent recommendation assistant.
I can help you with movie recommendations, technical support questions, and general documents.
Type your question anytime, or enter 'exit' to quit.");
    }
}

/// [REFERENCE]: ChatHistoryTool
/// [PURPOSE]: Returns a deterministic summary of recent conversation history.
public sealed class ChatHistoryTool : ITool
{
    public string Name => "ChatHistory";

    /// [REFERENCE]: ExecuteAsync
    /// [PURPOSE]: Fetches and formats the last 10 substantive history items.
    public Task<string> ExecuteAsync(string intentText, IEnumerable<ChatEntry>? history, CancellationToken ct)
    {
        var entries = history?
            .Where(h => !string.IsNullOrWhiteSpace(h.Content))
            .ToList() ?? [];

        if (entries.Count == 0)
            return Task.FromResult("We haven't started talking yet! How can I help you today?");

        var lastItems = entries
            .Where(h => DatasetStatsTool.IsSubstantive(h.Content))
            .TakeLast(10)
            .ToList();

        if (lastItems.Count == 0)
            return Task.FromResult("We haven't started talking yet! How can I help you today?");

        var sb = new StringBuilder();
        sb.AppendLine("Recent Conversation");
        sb.AppendLine("──────────────────────────────────────────────────");

        foreach (var item in lastItems)
        {
            var role = item.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase) ? "NextGen_AI" : "User";
            sb.AppendLine($"{role}: {item.Content}");
        }

        sb.AppendLine("──────────────────────────────────────────────────");
        return Task.FromResult(sb.ToString());
    }
}

/// [REFERENCE]: RecommendDocumentsTool
/// [PURPOSE]: Executes exact lookup, semantic retrieval, and hybrid LLM fallback for natural-language queries.
public sealed partial class RecommendDocumentsTool(IEmbeddingModel emb, DbStore store, int topN) : ITool
{
    private readonly IEmbeddingModel _emb = emb;
    private readonly DbStore _store = store;
    private readonly int _topN = Math.Max(1, topN);
    private readonly DocumentFormatter _formatter = new(store, emb);

    private enum QueryCategory
    {
        General,
        SpecificMovie,
        SpecificField
    }

    private sealed record IntentAnalysis(QueryCategory Category, string Dataset);

    private sealed record LlmRewriteResult(
        string? Dataset,
        string? TitleHint,
        string? CleanQuery,
        string? ExactLookupKind
    );

    public string Name => "RecommendDocuments";

    /// [REFERENCE]: ExecuteAsync
    /// [PURPOSE]: The primary recommendation logic flow including exact lookup, file-specific search, and semantic search.
    public async Task<string> ExecuteAsync(string intentText, IEnumerable<ChatEntry>? history, CancellationToken ct)
    {
        intentText ??= string.Empty;
        intentText = intentText.Trim();

        if (DocumentExtractor.IsGreeting(intentText))
            return string.Empty;

        var filters = AgentRouter.ParseFilters(intentText);
        var analysis = AnalyzeIntent(intentText);

        if (filters.IsExactLookup)
        {
            var exactAnswer = await _store.AnswerExactAsync(intentText, ct);
            if (!string.IsNullOrWhiteSpace(exactAnswer))
            {
                var ds = DocumentExtractor.NormalizeDataset(filters.Dataset);
                return $"{DocumentExtractor.DetectRequestedField(intentText)}: {exactAnswer}\n[Dataset: {ds} | Similarity: 1.00]";
            }

            var queryVectorExact = await _emb.CreateAsync(BuildSearchQuery(intentText, filters), ct);
            var rankedExact = await _store.SearchSimilarAsync(queryVectorExact, _topN, analysis.Dataset, intentText, ct);

            if (rankedExact.Count > 0)
                return await _formatter.HandleSpecificFieldAsync(intentText, rankedExact[0], ct);

            var llmRetry = await TryLlmFallbackAsync(intentText, ct);
            if (llmRetry is not null)
                return llmRetry;

            return "No information available in dataset.";
        }

        var isExplicitFileQuery =
            filters.FileType is not null ||
            intentText.Contains(".pdf", StringComparison.OrdinalIgnoreCase) ||
            intentText.Contains(".docx", StringComparison.OrdinalIgnoreCase) ||
            intentText.Contains(".txt", StringComparison.OrdinalIgnoreCase) ||
            FileKeywordRegex().IsMatch(intentText);

        if (isExplicitFileQuery)
        {
            var docByMention = await _store.FindDocumentByMentionAsync(intentText, ct);
            if (docByMention is not null)
            {
                var (_, foundName, foundDs, foundText) = docByMention.Value;
                if (!string.IsNullOrWhiteSpace(foundText))
                {
                    var questionOnly = intentText
                        .Replace(foundName, "", StringComparison.OrdinalIgnoreCase)
                        .Trim().Trim('-', ':', '.').Trim();
                    if (string.IsNullOrWhiteSpace(questionOnly))
                        questionOnly = "Summarise this document.";

                    var filePrompt =
$"""
You are a document assistant. Answer the user's question using ONLY the content of the provided file.
Do NOT use any external knowledge. If the answer is not in the file, say "This information is not in the file."

FILE NAME : {foundName}
USER QUESTION: {questionOnly}

FILE CONTENT:
{foundText}

ANSWER:
""";
                    var answer = await _emb.ChatAsync(filePrompt, ct);
                    var ext = Path.GetExtension(foundName).TrimStart('.').ToUpperInvariant();
                    if (string.IsNullOrWhiteSpace(ext))
                        ext = "TXT";

                    var fileSb = new StringBuilder();
                    fileSb.AppendLine("╔══════════════════════════════════════════════════╗");
                    fileSb.AppendLine("║       NextGen_AI  FILE-SPECIFIC ANSWER           ║");
                    fileSb.AppendLine("╚══════════════════════════════════════════════════╝");
                    fileSb.AppendLine($"FILE     : {foundName}");
                    fileSb.AppendLine($"TYPE     : {ext}");
                    fileSb.AppendLine($"DATASET  : {foundDs}");
                    fileSb.AppendLine("──────────────────────────────────────────────────");
                    fileSb.AppendLine();
                    fileSb.AppendLine(answer.Trim());
                    fileSb.AppendLine();
                    fileSb.AppendLine("──────────────────────────────────────────────────");
                    return fileSb.ToString();
                }
            }
        }

        var fastSearchQuery = BuildSearchQuery(intentText, filters);
        var queryVector = await _emb.CreateAsync(fastSearchQuery, ct);
        var ranked = await _store.SearchSimilarAsync(queryVector, _topN, analysis.Dataset, fastSearchQuery, ct);

        if (ranked.Count == 0 || ranked[0].Similarity < 0.15)
        {
            var llmRetry = await TryLlmFallbackAsync(intentText, ct);
            if (llmRetry is not null)
                return llmRetry;

            return $"Based on your query '{intentText}', no relevant information was found in the database.";
        }

        return await _formatter.FormatRecommendationsAsync(intentText, ranked, ct);
    }

    /// [REFERENCE]: TryLlmFallbackAsync
    /// [PURPOSE]: Attempts to resolve queries that failed first-pass heuristic search using LLM query rewriting.
    private async Task<string?> TryLlmFallbackAsync(string originalQuery, CancellationToken ct)
    {
        try
        {
            var rewrite = await RewriteQueryWithLlmAsync(_emb, originalQuery, ct);
            if (rewrite is null || string.IsNullOrWhiteSpace(rewrite.CleanQuery))
                return null;

            var dataset = DocumentExtractor.NormalizeDataset(rewrite.Dataset);
            var retryQuery = rewrite.CleanQuery!.Trim();

            if (!string.IsNullOrWhiteSpace(rewrite.ExactLookupKind) &&
                !rewrite.ExactLookupKind.Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                var exactPrompt = BuildExactFallbackQuery(originalQuery, rewrite);
                var exactAnswer = await _store.AnswerExactAsync(exactPrompt, ct);
                if (!string.IsNullOrWhiteSpace(exactAnswer))
                    return $"{rewrite.ExactLookupKind}: {exactAnswer}\n[Dataset: {dataset} | Similarity: 1.00]";
            }

            var retryVector = await _emb.CreateAsync(retryQuery, ct);
            var rankedRetry = await _store.SearchSimilarAsync(retryVector, _topN, dataset, retryQuery, ct);

            if (rankedRetry.Count == 0 || rankedRetry[0].Similarity < 0.15)
                return null;

            return await _formatter.FormatRecommendationsAsync(retryQuery, rankedRetry, ct);
        }
        catch
        {
            return null;
        }
    }

    /// [REFERENCE]: BuildExactFallbackQuery
    /// [PURPOSE]: Constructs an exact lookup prompt based on LLM rewrite hints.
    private static string BuildExactFallbackQuery(string originalQuery, LlmRewriteResult rewrite)
    {
        var field = string.IsNullOrWhiteSpace(rewrite.ExactLookupKind) ? "Description" : rewrite.ExactLookupKind;
        var title = string.IsNullOrWhiteSpace(rewrite.TitleHint) ? originalQuery : rewrite.TitleHint;
        return $"{field} of {title}";
    }

    /// [REFERENCE]: BuildSearchQuery
    /// [PURPOSE]: Cleans user intent text into a retrieval-friendly keyword string.
    private static string BuildSearchQuery(string intentText, SearchFilters filters)
    {
        if (!string.IsNullOrWhiteSpace(filters.TitleHint))
            return filters.TitleHint!;

        if (!string.IsNullOrWhiteSpace(filters.PersonHint))
            return filters.PersonHint!;

        var cleaned = intentText;

        cleaned = FillerPatterns().Replace(cleaned, "").Trim();

        cleaned = MovieKeywordRegex().IsMatch(cleaned) ? MovieKeywordRegex().Replace(cleaned, "") : cleaned;
        cleaned = WhitespaceRegex().Replace(cleaned, " ").Trim();

        return string.IsNullOrWhiteSpace(cleaned) ? intentText : cleaned;
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// [REFERENCE]: RewriteQueryWithLlmAsync
    /// [PURPOSE]: Calls LLM to normalize a complex query into specific retrieval parameters.
    private static async Task<LlmRewriteResult?> RewriteQueryWithLlmAsync(IEmbeddingModel emb, string userQuery, CancellationToken ct)
    {
        var prompt = $$"""
You are a query normalizer for a retrieval system.

Convert the user query into strict JSON with this schema:
{
  "dataset": "Movies|UserSupport|Documents|Unknown",
  "titleHint": "string or empty",
  "cleanQuery": "short cleaned search query",
  "exactLookupKind": "Actors|Director|Runtime|Year|Genre|Language|Country|Rating|Description|Mood|Weather|None"
}

Rules:
- Output JSON only.
- If the query is about a movie title, set dataset = Movies.
- If the query is about IT help, wifi, vpn, printer, login, network, password, set dataset = UserSupport.
- If the query is about a text/pdf/docx/file/document, set dataset = Documents.
- Remove filler words like "tell me about", "what do you know about".
- If asking for actor/runtime/director/genre/year/language/country/rating/description/mood/weather, set exactLookupKind accordingly.
- Keep cleanQuery short and retrieval-friendly.

User query:
{{userQuery}}
""";

        var raw = await emb.ChatAsync(prompt, ct);
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var json = ExtractJsonObject(raw);
        if (string.IsNullOrWhiteSpace(json))
            return null;

        return JsonSerializer.Deserialize<LlmRewriteResult>(
            json,
            JsonOptions);
    }

    /// [REFERENCE]: ExtractJsonObject
    /// [PURPOSE]: Utility to find and extract a JSON block from LLM text output.
    private static string? ExtractJsonObject(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
            return null;

        return text[start..(end + 1)];
    }

    /// [REFERENCE]: AnalyzeIntent
    /// [PURPOSE]: High-level classification of query intent to select the best search strategy.
    private static IntentAnalysis AnalyzeIntent(string intentText)
    {
        var filters = AgentRouter.ParseFilters(intentText);
        var lower = (intentText ?? string.Empty).Trim().ToLowerInvariant();
        var dataset = DocumentExtractor.NormalizeDataset(filters.Dataset);

        if (filters.IsExactLookup)
            return new IntentAnalysis(QueryCategory.SpecificField, dataset);

        var hasSpecificSignal =
            !string.IsNullOrWhiteSpace(filters.TitleHint) ||
            !string.IsNullOrWhiteSpace(filters.PersonHint) ||
            IntentSignalRegex().IsMatch(lower);

        if (hasSpecificSignal)
            return new IntentAnalysis(QueryCategory.SpecificMovie, dataset);

        return new IntentAnalysis(QueryCategory.General, dataset);
    }

    [GeneratedRegex(@"\b(file|document|pdf|docx|txt)\b", RegexOptions.IgnoreCase)]
    private static partial Regex FileKeywordRegex();

    [GeneratedRegex(@"\b(movie|film|document|file)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MovieKeywordRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\b(explain|summarize|summary|tell me about|details of|about)\b", RegexOptions.IgnoreCase)]
    private static partial Regex IntentSignalRegex();

    [GeneratedRegex(@"\bwhat do you know about\b|\bwhat you know about\b|\btell me about\b|\bshow me\b|\bgive me details about\b|\bdetails about\b|\bsummary of\b|\binfo about\b|\bwhat about\b", RegexOptions.IgnoreCase)]
    private static partial Regex FillerPatterns();
}