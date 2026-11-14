using System.Text.Json;
using System.Text.RegularExpressions;
namespace AIRecommendation.Core;

/// [REFERENCE]: DatasetStatsTool
/// [PURPOSE]: Provides dataset statistics and history counts.
public sealed partial class DatasetStatsTool(DbStore store, string historyFilePath) : ITool
{
    private readonly DbStore _store = store;
    private readonly string _historyFilePath = historyFilePath;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public string Name => "DatasetStats";

    /// [REFERENCE]: ExecuteAsync
    /// [PURPOSE]: Executes the tool logic to retrieve dataset statistics.
    public async Task<string> ExecuteAsync(string intentText, IEnumerable<ChatEntry>? history, CancellationToken ct)
    {
        var q = (intentText ?? string.Empty).Trim().ToLowerInvariant();

        string? dataset = null;
        if (q.Contains("movie")) dataset = "Movies";
        if (q.Contains("wifi") || q.Contains("support") || q.Contains("ticket") || q.Contains("error")) dataset = "UserSupport";
        if (q.Contains("document") || q.Contains("pdf") || q.Contains("docx") || q.Contains("text")) dataset = "Documents";

        if (LanguageKeywordRegex().IsMatch(q))
        {
            if (ListKeywordRegex().IsMatch(q) || q.Contains("what are"))
            {
                var langs = await _store.GetDistinctLanguagesAsync(dataset, ct);
                var str = langs.Count > 0 ? string.Join(", ", langs) : "None";
                return dataset is null ? $"Languages in dataset:\n{str}" : $"Languages in {dataset} dataset:\n{str}";
            }

            var n = await _store.CountDistinctLanguagesAsync(dataset, ct);
            return dataset is null ? $"Languages in dataset: {n}" : $"Languages in {dataset} dataset: {n}";
        }

        if (CountryKeywordRegex().IsMatch(q))
        {
            if (ListKeywordRegex().IsMatch(q) || q.Contains("what are"))
            {
                var countries = await _store.GetDistinctCountriesAsync(dataset, ct);
                var str = countries.Count > 0 ? string.Join(", ", countries) : "None";
                return dataset is null ? $"Countries in dataset:\n{str}" : $"Countries in {dataset} dataset:\n{str}";
            }

            var n = await _store.CountDistinctCountriesAsync(dataset, ct);
            return dataset is null ? $"Countries in dataset: {n}" : $"Countries in {dataset} dataset: {n}";
        }

        if (q.StartsWith("how many", StringComparison.OrdinalIgnoreCase)
            || q.Contains("count", StringComparison.OrdinalIgnoreCase)
            || q.Contains("total", StringComparison.OrdinalIgnoreCase)
            || q.Contains("statistics", StringComparison.OrdinalIgnoreCase))
        {
            var movieCount = await _store.CountDocumentsAsync("Movies", ct);
            var supportCount = await _store.CountDocumentsAsync("UserSupport", ct);
            var docCount = await _store.CountDocumentsAsync("Documents", ct);

            var historyCount = 0;
            if (File.Exists(_historyFilePath))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(_historyFilePath, ct);
                    var historyList = JsonSerializer.Deserialize<List<ChatEntry>>(
                        json,
                        JsonOptions);

                    if (historyList is not null)
                        historyCount = historyList.Count(h => IsSubstantive(h.Content));
                }
                catch
                {
                }
            }

            return $"Movies: {movieCount} | Support: {supportCount} | Documents: {docCount} | History: {historyCount}";
        }

        return "No information available in dataset.";
    }

    /// [REFERENCE]: IsSubstantive
    /// [PURPOSE]: Determines if a chat entry contains substantive content (not just greetings).
    public static bool IsSubstantive(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var clean = text.Trim().ToLowerInvariant();

        if (clean.Contains("introduce yourself", StringComparison.OrdinalIgnoreCase)
            || clean.Contains("show database statistics", StringComparison.OrdinalIgnoreCase)
            || clean == "hi"
            || clean.StartsWith("hello", StringComparison.OrdinalIgnoreCase)
            || clean.StartsWith("hey", StringComparison.OrdinalIgnoreCase)
            || clean.Contains("greetings", StringComparison.OrdinalIgnoreCase))
        {
            if (clean.Length < 40) return false;
        }

        if (text.Contains("NextGen_AI", StringComparison.OrdinalIgnoreCase)
            && (text.Contains("intelligent recommendation assistant", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Movies: ", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return true;
    }

    [GeneratedRegex(@"\b(languages?|langueages?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LanguageKeywordRegex();

    [GeneratedRegex(@"\b(list|name)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ListKeywordRegex();

    [GeneratedRegex(@"\b(country|countries|contrie|countrie)\b", RegexOptions.IgnoreCase)]
    private static partial Regex CountryKeywordRegex();
}
