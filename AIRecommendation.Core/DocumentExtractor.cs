using System.Text.RegularExpressions;
using System.Text;

namespace AIRecommendation.Core;

/// [REFERENCE]: DocumentExtractor
/// [PURPOSE]: Provides text extraction, highlight scoring, and summary generation from document datasets.
public static partial class DocumentExtractor
{
    /// [REFERENCE]: DetectRequestedField
    /// [PURPOSE]: Maps natural language intent to specific metadata fields like Actors, Director, etc.
    public static string DetectRequestedField(string intentText)
    {
        var lower = (intentText ?? string.Empty).ToLowerInvariant();

        if (ActorsRegex().IsMatch(lower))
            return "Actors";

        if (DirectorRegex().IsMatch(lower))
            return "Director";

        if (RuntimeRegex().IsMatch(lower))
            return "Runtime";

        if (YearFieldRegex().IsMatch(lower))
            return "Year";

        if (GenreFieldRegex().IsMatch(lower))
            return "Genre";

        if (LanguageRegex().IsMatch(lower))
            return "Language";

        if (CountryRegex().IsMatch(lower))
            return "Country";

        if (RatingRegex().IsMatch(lower))
            return "Rating";

        if (DescriptionRegex().IsMatch(lower))
            return "Description";

        if (MoodRegex().IsMatch(lower))
            return "Mood";

        if (WeatherRegex().IsMatch(lower))
            return "Weather";

        return "Field";
    }

    /// [REFERENCE]: IsGreeting
    /// [PURPOSE]: Detects simple greeting intent.
    public static bool IsGreeting(string text)
    {
        var s = (text ?? string.Empty).Trim().ToLowerInvariant();
        return s is "hi" or "hello" or "hey" or "hii" or "hola";
    }

    /// [REFERENCE]: NormalizeDataset
    /// [PURPOSE]: Normalizes dataset name used for logic and filtering.
    public static string NormalizeDataset(string? dataset)
    {
        if (string.IsNullOrWhiteSpace(dataset))
            return "Documents";

        return dataset.Trim().ToLowerInvariant() switch
        {
            "movies" => "Movies",
            "support" => "UserSupport",
            "usersupport" => "UserSupport",
            "documents" => "Documents",
            _ => "Documents"
        };
    }

    /// [REFERENCE]: BuildDocumentInsight
    /// [PURPOSE]: Main entry point for generating document-level summary insights.
    public static string BuildDocumentInsight(string intentText, string docText, string fileName)
    {
        return BuildCleanDocumentSummary(intentText, docText, fileName);
    }

    /// [REFERENCE]: ExtractHighlights
    /// [PURPOSE]: Extracts the most relevant sentences from docText matching the users query.
    public static List<string> ExtractHighlights(string docText, string query, string fileName, int maxItems = 3)
    {
        if (string.IsNullOrWhiteSpace(docText)) return [];

        var normalizedQuery = NormalizeSearchText(query);
        var queryTerms = TokenizeForSearch(normalizedQuery);
        var fileTerms = TokenizeForSearch(NormalizeSearchText(Path.GetFileNameWithoutExtension(fileName)));

        var sentences = SplitSentences(CleanDocumentText(docText)).ToList();

        var scored = sentences
            .Select(s => new { Text = NormalizeSingleLine(s), Score = ScoreParagraph(s, normalizedQuery, queryTerms, fileTerms) })
            .Where(x => x.Text.Length > 30 && x.Text.Length < 300)
            .OrderByDescending(x => x.Score)
            .Take(maxItems)
            .Select(x => x.Text)
            .ToList();

        return scored;
    }

    /// [REFERENCE]: BuildCleanDocumentSummary
    /// [PURPOSE]: Selects best relevant section and formats it as a displayable summary string.
    public static string BuildCleanDocumentSummary(string intentText, string docText, string fileName)
    {
        var section = ExtractBestRelevantSection(docText, intentText, fileName);
        if (string.IsNullOrWhiteSpace(section))
            return "No summary available.";

        var clean = NormalizeSectionForDisplay(section);
        if (string.IsNullOrWhiteSpace(clean))
            return "No summary available.";

        var title = PickTitleFromDataset(docText, fileName);
        var paragraphs = clean
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();

        if (paragraphs.Count == 0)
            return "No summary available.";

        var first = paragraphs[0];
        var rest = paragraphs.Skip(1).ToList();

        if (LooksLikeNewHeading(first) && rest.Count > 0)
        {
            var body = string.Join(" ", rest);
            body = NormalizeSingleLine(body);
            body = RemoveLeadingTitleEcho(body, title);
            body = TrimToLength(body, 420);

            if (string.IsNullOrWhiteSpace(body))
                return first;

            return $"{first}: {body}";
        }

        var compact = NormalizeSingleLine(string.Join(" ", paragraphs));
        compact = RemoveLeadingTitleEcho(compact, title);
        compact = TrimToLength(compact, 420);

        return string.IsNullOrWhiteSpace(compact) ? "No summary available." : compact;
    }

    /// [REFERENCE]: RemoveLeadingTitleEcho
    /// [PURPOSE]: Removes redundant title header from the start of extracted text blocks.
    private static string RemoveLeadingTitleEcho(string text, string title)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(title))
            return text;

        var normalizedText = text.Trim();
        var normalizedTitle = title.Trim();

        if (normalizedText.StartsWith(normalizedTitle + " ", StringComparison.OrdinalIgnoreCase))
            return normalizedText[(normalizedTitle.Length + 1)..].Trim();

        if (normalizedText.StartsWith(normalizedTitle + ":", StringComparison.OrdinalIgnoreCase))
            return normalizedText[(normalizedTitle.Length + 1)..].Trim();

        return normalizedText;
    }

    /// [REFERENCE]: ExtractBestRelevantSection
    /// [PURPOSE]: Scores paragraphs/headings and returns the one most relevant to the query.
    private static string ExtractBestRelevantSection(string docText, string query, string? fileName = null)
    {
        if (string.IsNullOrWhiteSpace(docText))
            return "No information available in dataset.";

        var cleanedText = CleanDocumentText(docText);
        var normalizedQuery = NormalizeSearchText(query);
        var queryTerms = TokenizeForSearch(normalizedQuery);
        var fileTerms = TokenizeForSearch(NormalizeSearchText(Path.GetFileNameWithoutExtension(fileName ?? string.Empty)));

        var headingBlock = TryExtractHeadingBlock(cleanedText, normalizedQuery, queryTerms);
        if (!string.IsNullOrWhiteSpace(headingBlock))
            return NormalizeSectionForDisplay(TrimToLength(headingBlock, 900));

        var paragraphs = SplitParagraphsForSearch(cleanedText).ToList();
        if (paragraphs.Count == 0)
            return TrimToLength(NormalizeSectionForDisplay(cleanedText), 700);

        var scored = paragraphs
            .Select(p => new
            {
                Text = p,
                Score = ScoreParagraph(p, normalizedQuery, queryTerms, fileTerms)
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Text.Length > 60 ? 1 : 0)
            .ThenBy(x => x.Text.Length)
            .ToList();

        var best = scored.FirstOrDefault();
        if (best is null || best.Score <= 0)
            return TrimToLength(NormalizeSectionForDisplay(paragraphs[0]), 900);

        return TrimToLength(NormalizeSectionForDisplay(best.Text), 900);
    }

    /// [REFERENCE]: TryExtractHeadingBlock
    /// [PURPOSE]: Attempts to find an explicit heading matching query terms and returns the following block.
    private static string? TryExtractHeadingBlock(string text, string normalizedQuery, List<string> queryTerms)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(normalizedQuery))
            return null;

        var lines = text
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();

        if (lines.Count == 0)
            return null;

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i].Trim();
            var normalizedLine = NormalizeSearchText(line);
            var normalizedHeading = HeadingPrefixOnlyRegex().Replace(normalizedLine, "").Trim();

            var exactHeading =
                normalizedHeading.Equals(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                normalizedHeading.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                normalizedQuery.Contains(normalizedHeading, StringComparison.OrdinalIgnoreCase);

            var tokenHits = queryTerms.Count(t => Regex.IsMatch(normalizedHeading, $@"\b{Regex.Escape(t)}\b", RegexOptions.IgnoreCase));
            var nearHeading = tokenHits >= Math.Max(1, Math.Min(queryTerms.Count, 2));

            if (!(exactHeading || nearHeading))
                continue;

            if (line.Length > 140)
                continue;

            var block = new List<string> { line };
            var nonEmptyAfter = 0;

            for (var j = i + 1; j < lines.Count; j++)
            {
                var next = lines[j].Trim();
                if (IsPageMarkerLine(next))
                    continue;

                if (LooksLikeNewHeading(next) && nonEmptyAfter >= 2)
                    break;

                block.Add(next);
                nonEmptyAfter++;

                if (block.Count >= 10)
                    break;
            }

            var result = string.Join("\n", block).Trim();
            if (!string.IsNullOrWhiteSpace(result))
                return result;
        }

        return null;
    }

    /// [REFERENCE]: SplitParagraphsForSearch
    /// [PURPOSE]: Splits document text into manageable paragraph blocks or sliding windows.
    private static IEnumerable<string> SplitParagraphsForSearch(string text)
    {
        var raw = SplitParagraphsRegex().Split(text ?? string.Empty)
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .ToList();

        if (raw.Count <= 1)
        {
            var lines = (text ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Where(x => !IsPageMarkerLine(x))
                .ToList();

            const int blockSize = 8;
            for (var i = 0; i < lines.Count; i += blockSize)
                yield return string.Join("\n", lines.Skip(i).Take(blockSize));

            yield break;
        }

        foreach (var item in raw)
        {
            if (!IsPageMarkerLine(item))
                yield return item;
        }
    }

    /// [REFERENCE]: CleanDocumentText
    /// [PURPOSE]: Standardizes line endings and removes page noise from extracted text.
    private static string CleanDocumentText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var lines = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.None);

        var kept = new List<string>(lines.Length);

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                kept.Add(string.Empty);
                continue;
            }

            if (IsPageMarkerLine(line))
                continue;

            kept.Add(line);
        }

        var cleaned = string.Join("\n", kept);
        cleaned = MultiNewlineRegex().Replace(cleaned, "\n\n");
        return cleaned.Trim();
    }

    /// [REFERENCE]: IsPageMarkerLine
    /// [PURPOSE]: Detects lines indicating PDF/Doc page breaks to avoid fragment noise.
    private static bool IsPageMarkerLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return false;

        var normalized = NormalizeSearchText(line);

        return PageNumberMarkerRegex().IsMatch(normalized) ||
               PagePrefixMarkerRegex().IsMatch(normalized) ||
               PageDividerMarkerRegex().IsMatch(normalized) ||
               normalized.Contains("page number");
    }

    /// [REFERENCE]: LooksLikeNewHeading
    /// [PURPOSE]: Heuristically identifies lines that serve as section titles.
    private static bool LooksLikeNewHeading(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return false;

        var trimmed = line.Trim();

        if (trimmed.Length > 90)
            return false;

        if (trimmed.EndsWith(':'))
            return true;

        if (HeadingPrefixRegex().IsMatch(trimmed))
            return true;

        if (HeadingKeywordRegex().IsMatch(trimmed))
            return true;

        var words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length <= 7 && words.Count(w => char.IsLetter(w[0]) && char.IsUpper(w[0])) >= Math.Max(2, words.Length / 2);
    }

    /// [REFERENCE]: NormalizeSearchText
    /// [PURPOSE]: Normalizes text for case-insensitive matching.
    private static string NormalizeSearchText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var value = text.Replace('_', ' ').Replace('-', ' ');
        value = MultiWhitespaceRegex().Replace(value, " ").Trim();
        return value.ToLowerInvariant();
    }

    /// [REFERENCE]: NormalizeSectionForDisplay
    /// [PURPOSE]: Re-joins line breaks into cohesive paragraphs for terminal display.
    private static string NormalizeSectionForDisplay(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var lines = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !IsPageMarkerLine(x))
            .ToList();

        if (lines.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();
        var current = new StringBuilder();

        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            var forceBreak =
                LooksLikeNewHeading(trimmed) ||
                BulletPointRegex().IsMatch(trimmed) ||
                DayMarkerRegex().IsMatch(trimmed);

            if (forceBreak)
            {
                FlushCurrent(current, sb);
                sb.AppendLine(trimmed);
                continue;
            }

            if (current.Length == 0)
            {
                current.Append(trimmed);
                continue;
            }

            if (EndsSentence(current.ToString()) || StartsNewSentence(trimmed))
            {
                FlushCurrent(current, sb);
                current.Append(trimmed);
            }
            else
            {
                current.Append(' ');
                current.Append(trimmed);
            }
        }

        FlushCurrent(current, sb);

        var result = MultiWhitespaceOrTabRegex().Replace(sb.ToString().Trim(), " ");
        result = MultiNewlineRegex().Replace(result, "\n\n");
        return result;
    }

    /// [REFERENCE]: FlushCurrent
    /// [PURPOSE]: Flushes buffered text into a single cohesive paragraph string.
    private static void FlushCurrent(StringBuilder current, StringBuilder output)
    {
        if (current.Length == 0)
            return;

        output.AppendLine(current.ToString().Trim());
        current.Clear();
    }

    /// [REFERENCE]: EndsSentence
    /// [PURPOSE]: Detects if text ends with terminal punctuation.
    private static bool EndsSentence(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var t = text.TrimEnd();
        return t.EndsWith('.') || t.EndsWith('!') || t.EndsWith('?') || t.EndsWith(':');
    }

    /// [REFERENCE]: StartsNewSentence
    /// [PURPOSE]: Detects if text starts with an uppercase letter.
    private static bool StartsNewSentence(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var trimmed = text.Trim();
        return StartsWithUpperOrDigitRegex().IsMatch(trimmed);
    }

    /// [REFERENCE]: TokenizeForSearch
    /// [PURPOSE]: Tokenizes text into search-friendly keywords, removing common stopwords.
    private static List<string> TokenizeForSearch(string text)
    {
        var stopwords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the","a","an","of","for","to","in","on","at","by","is","are","was","were",
            "what","tell","me","about","do","you","know","this","that","from","with",
            "and","or","it","my","your"
        };

        return [.. TokenizeWordsRegex().Matches(text ?? string.Empty)
            .Select(m => m.Value)
            .Where(t => !stopwords.Contains(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// [REFERENCE]: ScoreParagraph
    /// [PURPOSE]: Heuristic scoring function for ranking document paragraphs against a query.
    private static double ScoreParagraph(string paragraph, string normalizedQuery, List<string> queryTerms, List<string> fileTerms)
    {
        var normalizedParagraph = NormalizeSearchText(paragraph);
        double score = 0;

        if (!string.IsNullOrWhiteSpace(normalizedQuery))
        {
            if (normalizedParagraph.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
                score += 25;

            foreach (var queryPart in normalizedQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if ((queryPart.Length >= 4 || char.IsDigit(queryPart[0])) && normalizedParagraph.Contains(queryPart, StringComparison.OrdinalIgnoreCase))
                    score += 0.75;
            }
        }

        foreach (var term in queryTerms)
        {
            var matches = Regex.Count(normalizedParagraph, $@"\b{Regex.Escape(term)}\b", RegexOptions.IgnoreCase);
            score += matches * 3.5;
        }

        foreach (var term in fileTerms)
        {
            var matches = Regex.Count(normalizedParagraph, $@"\b{Regex.Escape(term)}\b", RegexOptions.IgnoreCase);
            score += matches * 2.0;
        }

        if (queryTerms.Count > 1)
        {
            var matchedTerms = queryTerms.Count(t => Regex.IsMatch(normalizedParagraph, $@"\b{Regex.Escape(t)}\b", RegexOptions.IgnoreCase));
            score += matchedTerms * 2.0;
        }

        if (paragraph.Contains("Title:", StringComparison.OrdinalIgnoreCase))
            score += 1.0;

        if (paragraph.Contains("Description:", StringComparison.OrdinalIgnoreCase)
            || paragraph.Contains("Overview:", StringComparison.OrdinalIgnoreCase)
            || paragraph.Contains("Summary:", StringComparison.OrdinalIgnoreCase))
            score += 1.0;

        return score;
    }

    /// [REFERENCE]: SplitParagraphs
    /// [PURPOSE]: Simple paragraph splitter.
    public static IEnumerable<string> SplitParagraphs(string text)
    {
        return SplitParagraphsRegex().Split(text ?? string.Empty)
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p));
    }

    /// [REFERENCE]: SplitSentences
    /// [PURPOSE]: Simple sentence splitter.
    public static IEnumerable<string> SplitSentences(string text)
    {
        return SplitSentencesRegex().Split(text ?? string.Empty)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x));
    }

    /// [REFERENCE]: NormalizeSingleLine
    /// [PURPOSE]: Collapses text into a single sanitized line.
    public static string NormalizeSingleLine(string text)
    {
        return MultiWhitespaceRegex().Replace((text ?? string.Empty).Replace("\r", " ").Replace("\n", " "), " ").Trim();
    }

    /// [REFERENCE]: NormalizeParagraph
    /// [PURPOSE]: Normalizes whitespace within a paragraph.
    public static string NormalizeParagraph(string text)
    {
        return MultiWhitespaceOrTabRegex().Replace((text ?? string.Empty).Replace("\r", "\n"), " ").Trim();
    }

    /// [REFERENCE]: TrimToLength
    /// [PURPOSE]: Truncates text with ellipses if it exceeds maxLength.
    public static string TrimToLength(string text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length <= maxLength)
            return text;

        return text[..Math.Max(0, maxLength - 3)].TrimEnd() + "...";
    }

    /// [REFERENCE]: ExtractLabelValue
    /// [PURPOSE]: Extracts metadata values following common field labels in dataset text.
    public static string? ExtractLabelValue(string text, string label)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(label))
            return null;

        var idx = text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            return null;

        var startValueIdx = idx + label.Length;
        while (startValueIdx < text.Length && char.IsWhiteSpace(text[startValueIdx]))
            startValueIdx++;

        if (startValueIdx >= text.Length)
            return null;

        var remaining = text[startValueIdx..];
        var stopIdx = remaining.Length;

        string[] labels =
        [
            "Genre:", "Director:", "Actors:", "Description:", "Keywords:",
            "Weather:", "Mood:", "Language:", "Country:", "IMDb", "Runtime", "URL:",
            "Year:", "IMDb Rating:", "Runtime (mins):", "Release Date:", "Released:",
            "Problem:", "Symptoms:", "Causes:", "Resolution Steps:", "Resolution:",
            "Platform:", "Tags:", "Title:", "Category:", "Overview:", "Synopsis:", "Plot:"
        ];

        foreach (var l in labels)
        {
            var currentIdx = 0;
            while (true)
            {
                var foundIdx = remaining.IndexOf(l, currentIdx, StringComparison.OrdinalIgnoreCase);
                if (foundIdx < 0)
                    break;

                var isStartingLabel = foundIdx == 0
                    || remaining[foundIdx - 1] == '\n'
                    || remaining[foundIdx - 1] == '\r';

                if (!isStartingLabel)
                {
                    var prevChar = remaining[foundIdx - 1];
                    if (prevChar is ' ' or '.' or ',' or ';' or '|')
                        isStartingLabel = true;
                }

                if (isStartingLabel)
                {
                    if (foundIdx < stopIdx)
                        stopIdx = foundIdx;
                    break;
                }

                currentIdx = foundIdx + l.Length;
                if (currentIdx >= remaining.Length)
                    break;
            }
        }

        var value = remaining[..stopIdx].Trim().TrimEnd('.', ';', ',');
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// [REFERENCE]: PickTitleFromDataset
    /// [PURPOSE]: Heuristically selects the best display title for a document.
    public static string PickTitleFromDataset(string? docText, string fallbackFileName)
    {
        if (string.IsNullOrWhiteSpace(docText))
            return (fallbackFileName ?? string.Empty).Replace(".csv", "", StringComparison.OrdinalIgnoreCase);

        var t = ExtractLabelValue(docText, "Title:");
        if (!string.IsNullOrWhiteSpace(t))
            return t;

        var lines = docText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines)
        {
            var cleanLine = line.Trim();
            if (cleanLine.Contains("Page Number", StringComparison.OrdinalIgnoreCase)) continue;
            if (cleanLine.StartsWith("---") && cleanLine.EndsWith("---")) continue;
            if (cleanLine.Length > 2 && cleanLine.Length < 100) return cleanLine;
        }

        return (fallbackFileName ?? string.Empty).Replace(".csv", "", StringComparison.OrdinalIgnoreCase);
    }

    /// [REFERENCE]: PickDescriptionFromDataset
    /// [PURPOSE]: Heuristically selects the best description/overview field from document text.
    public static string? PickDescriptionFromDataset(string docText)
    {
        return ExtractLabelValue(docText, "Description:")
            ?? ExtractLabelValue(docText, "Problem:")
            ?? ExtractLabelValue(docText, "Plot:")
            ?? ExtractLabelValue(docText, "Overview:")
            ?? ExtractLabelValue(docText, "Synopsis:");
    }

    [GeneratedRegex(@"\bactor[s]?\b|\bcast\b|\bwho is in\b", RegexOptions.IgnoreCase)]
    private static partial Regex ActorsRegex();

    [GeneratedRegex(@"\bdirector\b|\bdirected by\b", RegexOptions.IgnoreCase)]
    private static partial Regex DirectorRegex();

    [GeneratedRegex(@"\bruntime\b|\bduration\b|\bhow long\b|\blength\b", RegexOptions.IgnoreCase)]
    private static partial Regex RuntimeRegex();

    [GeneratedRegex(@"\byear\b|\breleased\b|\brelease date\b|\bwhen was\b", RegexOptions.IgnoreCase)]
    private static partial Regex YearFieldRegex();

    [GeneratedRegex(@"\bgenre\b", RegexOptions.IgnoreCase)]
    private static partial Regex GenreFieldRegex();

    [GeneratedRegex(@"\bdescription\b|\bplot\b|\boverview\b|\bsynopsis\b", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionRegex();

    [GeneratedRegex(@"\bmood\b|\bvibe\b|\btone\b", RegexOptions.IgnoreCase)]
    private static partial Regex MoodRegex();

    [GeneratedRegex(@"\bweather\b|\bclimate\b", RegexOptions.IgnoreCase)]
    private static partial Regex WeatherRegex();

    [GeneratedRegex(@"\blanguage\b|\bspoken\b|\btongue\b", RegexOptions.IgnoreCase)]
    private static partial Regex LanguageRegex();

    [GeneratedRegex(@"\bcountry\b|\borigin\b|\bfrom where\b", RegexOptions.IgnoreCase)]
    private static partial Regex CountryRegex();

    [GeneratedRegex(@"\brating\b|\bscore\b|\bimdb rating\b|\bcritics\b", RegexOptions.IgnoreCase)]
    private static partial Regex RatingRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex MultiNewlineRegex();

    [GeneratedRegex(@"^page number\s*:\s*\d+", RegexOptions.IgnoreCase)]
    private static partial Regex PageNumberMarkerRegex();

    [GeneratedRegex(@"^page\s+\d+", RegexOptions.IgnoreCase)]
    private static partial Regex PagePrefixMarkerRegex();

    [GeneratedRegex(@"^[-=]{3,}\s*page", RegexOptions.IgnoreCase)]
    private static partial Regex PageDividerMarkerRegex();

    [GeneratedRegex(@"^\d+[\.\)]\s+[A-Za-z]", RegexOptions.IgnoreCase)]
    private static partial Regex HeadingPrefixRegex();

    [GeneratedRegex(@"^(week|day|title|summary|overview|routine|goals?|what it is|what it is strong at|simple way to understand it)\b", RegexOptions.IgnoreCase)]
    private static partial Regex HeadingKeywordRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiWhitespaceRegex();

    [GeneratedRegex(@"[ \t]+")]
    private static partial Regex MultiWhitespaceOrTabRegex();

    [GeneratedRegex(@"^[A-Z0-9]")]
    private static partial Regex StartsWithUpperOrDigitRegex();

    [GeneratedRegex(@"[a-z0-9]+", RegexOptions.IgnoreCase)]
    private static partial Regex TokenizeWordsRegex();

    [GeneratedRegex(@"(?<=[\.\!\?])\s+")]
    private static partial Regex SplitSentencesRegex();

    [GeneratedRegex(@"(\r?\n){2,}")]
    private static partial Regex SplitParagraphsRegex();

    [GeneratedRegex(@"^[•\-\*\?]")]
    private static partial Regex BulletPointRegex();

    [GeneratedRegex(@"^day\s+\d+[:\-]?", RegexOptions.IgnoreCase)]
    private static partial Regex DayMarkerRegex();

    [GeneratedRegex(@"^\d+[\.\)]\s*")]
    private static partial Regex HeadingPrefixOnlyRegex();
}
