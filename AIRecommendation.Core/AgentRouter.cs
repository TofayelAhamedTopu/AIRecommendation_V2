using System.Text.RegularExpressions;

namespace AIRecommendation.Core;

/// [REFERENCE]: AgentRouter
/// [PURPOSE]: Routes user input to the correct tool and extracts deterministic filters without LLM calls.
public sealed partial class AgentRouter
{
    /// [REFERENCE]: RouteAsync
    /// [PURPOSE]: Routes input to Greeting, ChatHistory, DatasetStats, or RecommendDocuments.
    public static Task<(string toolName, string intentText)> RouteAsync(string input)
    {
        input ??= string.Empty;
        var trimmed = input.Trim();
        var text = trimmed.ToLowerInvariant();

        if (IsSimpleGreeting(text))
            return Task.FromResult(("Greeting", trimmed));

        if (IsHistoryQuery(text))
            return Task.FromResult(("ChatHistory", trimmed));

        if (IsDatasetStatsQuery(text))
            return Task.FromResult(("DatasetStats", trimmed));

        return Task.FromResult(("RecommendDocuments", trimmed));
    }

    /// [REFERENCE]: IsMetaQuery
    /// [PURPOSE]: Detects whether the input is a non-search meta query.
    public static bool IsMetaQuery(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var lower = text.ToLowerInvariant();
        return IsHistoryQuery(lower) || IsDatasetStatsQuery(lower);
    }

    /// [REFERENCE]: ParseFilters
    /// [PURPOSE]: Parses dataset, metadata, file type, exact-lookup type, and title/topic hints.
    public static SearchFilters ParseFilters(string input)
    {
        input ??= string.Empty;
        var text = input.Trim();
        var lower = text.ToLowerInvariant();

        var exactLookupKind = GetExactLookupKind(lower);
        var isExactLookup = exactLookupKind != "None";

        string? fileType = null;
        if (PdfRegex().IsMatch(lower))
            fileType = "pdf";
        else if (DocxRegex().IsMatch(lower))
            fileType = "docx";
        else if (TxtRegex().IsMatch(lower))
            fileType = "txt";

        int? year = null;
        var yearMatch = YearRegex().Match(lower);
        if (yearMatch.Success && int.TryParse(yearMatch.Value, out var parsedYear))
            year = parsedYear;

        var titleHint =
            ExtractQuotedTitle(text)
            ?? ExtractTitleFromExactQuestion(text, exactLookupKind)
            ?? ExtractNaturalTopicHint(text)
            ?? ExtractTitleAfterKeywords(text);

        var personHint = ExtractPersonHint(text);

        string? dataset = DetectDataset(lower, titleHint, personHint, exactLookupKind, fileType);

        string? language = ExtractKnownValue(lower, [
            "english", "arabic", "french", "german", "spanish", "italian", "hindi", "japanese", "korean", "turkish", "bangla"
        ]);

        string? country = ExtractKnownValue(lower, [
            "usa", "uk", "united kingdom", "france", "germany", "spain", "italy", "india", "japan", "korea"
        ]);

        string? genre = ExtractKnownValue(lower, [
            "horror", "comedy", "drama", "thriller", "action", "romance", "sci-fi", "science fiction", "crime", "adventure", "family", "animation"
        ]);

        return new SearchFilters(
            Dataset: dataset,
            Language: language,
            Country: NormalizeCountry(country),
            Genre: NormalizeGenre(genre),
            Year: year,
            FileType: fileType,
            TitleHint: titleHint,
            PersonHint: personHint,
            IsExactLookup: isExactLookup,
            ExactLookupKind: exactLookupKind
        );
    }

    /// [REFERENCE]: DetectDataset
    /// [PURPOSE]: Chooses the most likely dataset from explicit cues before fallback logic runs.
    private static string? DetectDataset(
        string lower,
        string? titleHint,
        string? personHint,
        string exactLookupKind,
        string? fileType)
    {
        if (FileMentionRegex().IsMatch(lower) || fileType is not null)
            return "Documents";

        if (ContainsSupportCue(lower))
            return "UserSupport";

        if (ContainsMovieCue(lower))
            return "Movies";

        if (!string.Equals(exactLookupKind, "None", StringComparison.OrdinalIgnoreCase))
            return "Movies";

        if (!string.IsNullOrWhiteSpace(personHint))
            return "Movies";

        if (!string.IsNullOrWhiteSpace(titleHint) && MovieSignalRegex().IsMatch(lower))
            return "Movies";

        return null;
    }

    /// [REFERENCE]: ContainsMovieCue
    /// [PURPOSE]: Detects movie-oriented wording.
    private static bool ContainsMovieCue(string lower)
    {
        return lower.Contains("movie")
               || lower.Contains("movies")
               || lower.Contains("film")
               || lower.Contains("films")
               || lower.Contains("cinema")
               || ImdbRegex().IsMatch(lower);
    }

    /// [REFERENCE]: ContainsSupportCue
    /// [PURPOSE]: Detects user-support and IT help wording.
    private static bool ContainsSupportCue(string lower)
    {
        return lower.Contains("support")
               || lower.Contains("ticket")
               || lower.Contains("issue")
               || lower.Contains("error")
               || lower.Contains("wifi")
               || lower.Contains("vpn")
               || lower.Contains("laptop")
               || lower.Contains("printer")
               || lower.Contains("network")
               || lower.Contains("router")
               || lower.Contains("dns")
               || lower.Contains("server")
               || lower.Contains("login")
               || lower.Contains("password")
               || lower.Contains("internet")
               || lower.Contains("connection")
               || lower.Contains("connected")
               || lower.Contains("disconnect")
               || lower.Contains("working")
               || lower.Contains("cannot connect")
               || lower.Contains("failed")
               || lower.Contains("webcam")
               || lower.Contains("hdmi")
               || lower.Contains("bluetooth")
               || lower.Contains("microphone")
               || lower.Contains("audio")
               || lower.Contains("display")
               || lower.Contains("screen")
               || lower.Contains("keyboard")
               || lower.Contains("mouse")
               || lower.Contains("outlook")
               || lower.Contains("teams")
               || lower.Contains("zoom")
               || lower.Contains("email")
               || lower.Contains("office")
               || lower.Contains("onedrive")
               || lower.Contains("sharepoint")
               || lower.Contains("Ram");
    }

    /// [REFERENCE]: IsSimpleGreeting
    /// [PURPOSE]: Detects greeting-only input.
    private static bool IsSimpleGreeting(string text)
    {
        return text is "hi" or "hello" or "hey" or "good morning" or "good evening" or "who are you" or "introduce yourself"
               || text.StartsWith("hi ")
               || text.StartsWith("hello ")
               || text.StartsWith("hey ")
               || text.Contains("greet me")
               || text.Contains("introduce yourself");
    }

    /// [REFERENCE]: IsHistoryQuery
    /// [PURPOSE]: Detects chat history queries.
    private static bool IsHistoryQuery(string text)
    {
        return text.Contains("history")
               || text.Contains("previous chat")
               || text.Contains("summarize our chat")
               || text.Contains("talked about")
               || text.Contains("said earlier");
    }

    /// [REFERENCE]: IsDatasetStatsQuery
    /// [PURPOSE]: Detects dataset statistics queries.
    public static bool IsDatasetStatsQuery(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var lower = text.ToLowerInvariant();

        bool hasCountKeyword =
            lower.Contains("how many") ||
            CountKeywordRegex().IsMatch(lower);

        bool hasDatasetKeyword =
            DatasetKeywordRegex().IsMatch(lower);

        return hasCountKeyword && hasDatasetKeyword;
    }

    /// [REFERENCE]: GetExactLookupKind
    /// [PURPOSE]: Detects exact field intent such as actors, director, runtime, year, genre, or description.
    private static string GetExactLookupKind(string lower)
    {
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

        if (CountryQuestionRegex().IsMatch(lower))
            return "Country";

        if (RatingRegex().IsMatch(lower))
            return "Rating";

        if (DescriptionRegex().IsMatch(lower))
            return "Description";

        if (MoodRegex().IsMatch(lower))
            return "Mood";

        if (WeatherRegex().IsMatch(lower))
            return "Weather";

        return "None";
    }

    /// [REFERENCE]: ExtractKnownValue
    /// [PURPOSE]: Finds a known value inside the input.
    private static string? ExtractKnownValue(string lower, IEnumerable<string> values)
    {
        foreach (var value in values.OrderByDescending(v => v.Length))
        {
            if (Regex.IsMatch(lower, $@"\b{Regex.Escape(value)}\b", RegexOptions.IgnoreCase))
                return value;
        }

        return null;
    }

    /// [REFERENCE]: ExtractQuotedTitle
    /// [PURPOSE]: Extracts a quoted title/topic like "Goldfinger".
    private static string? ExtractQuotedTitle(string input)
    {
        var match = QuoteRegex().Match(input);
        return match.Success ? CleanCapturedValue(match.Groups[1].Value) : null;
    }

    /// [REFERENCE]: ExtractTitleFromExactQuestion
    /// [PURPOSE]: Extracts the target title from exact field questions like "who is actor of goldfinger".
    private static string? ExtractTitleFromExactQuestion(string input, string exactLookupKind)
    {
        if (string.Equals(exactLookupKind, "None", StringComparison.OrdinalIgnoreCase))
            return null;

        var patterns = new[]
        {
        ActorsQuestionRegex(),
        DirectorsQuestionRegex(),
        GenreQuestionRegex(),
        LanguageQuestionRegex(),
        CountryQuestionRegex(),
        RatingQuestionRegex(),
        RuntimeQuestionRegex(),
        YearQuestionRegex(),
        DescriptionQuestionRegex()
    };

        foreach (var regex in patterns)
        {
            var match = regex.Match(input);
            if (!match.Success)
                continue;

            for (int i = 1; i < match.Groups.Count; i++)
            {
                var value = CleanCapturedValue(match.Groups[i].Value);
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
        }

        return null;
    }

    /// [REFERENCE]: ExtractNaturalTopicHint
    /// [PURPOSE]: Extracts a likely movie/document topic from natural phrasing like "tell me about skyfall movie" or "what about gemini".
    private static string? ExtractNaturalTopicHint(string input)
    {
        var patterns = new[]
        {
            KnowAboutRegex(),
            TellMeAboutRegex(),
            ShowMeRegex(),
            GiveMeDetailsRegex(),
            SummaryOfRegex(),
            ExplainRegex()
        };

        foreach (var regex in patterns)
        {
            var match = regex.Match(input);
            if (!match.Success)
                continue;

            var value = CleanCapturedValue(match.Groups[1].Value);
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }

        return null;
    }

    /// [REFERENCE]: ExtractTitleAfterKeywords
    /// [PURPOSE]: Extracts a likely title/topic after common query keywords.
    private static string? ExtractTitleAfterKeywords(string input)
    {
        var patterns = new[]
        {
            AboutRegex(),
            TitleKeywordRegex(),
            MovieSuffixRegex(),
            MoviePrefixRegex()
        };

        foreach (var regex in patterns)
        {
            var match = regex.Match(input);
            if (!match.Success)
                continue;

            var value = CleanCapturedValue(match.Groups[1].Value);
            if (!string.IsNullOrWhiteSpace(value) && value.Length >= 2)
                return value;
        }

        return null;
    }

    /// [REFERENCE]: CleanCapturedValue
    /// [PURPOSE]: Normalizes extracted title/topic text by removing trailing noise.
    private static string? CleanCapturedValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var cleaned = value.Trim().Trim('?', '.', '!', '"', '\'');
        cleaned = NoiseWordsRegex().Replace(cleaned, "").Trim();
        cleaned = WhitespaceRegex().Replace(cleaned, " ").Trim();

        return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
    }

    /// [REFERENCE]: ExtractPersonHint
    /// [PURPOSE]: Extracts the target title from actor/director style questions.
    private static string? ExtractPersonHint(string input)
    {
        var match = PersonQuestionRegex().Match(input);
        if (!match.Success)
            return null;

        return CleanCapturedValue(match.Groups[2].Value);
    }

    /// [REFERENCE]: NormalizeCountry
    /// [PURPOSE]: Normalizes country aliases.
    private static string? NormalizeCountry(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value.ToLowerInvariant() switch
        {
            "united kingdom" => "UK",
            "usa" => "USA",
            _ => value
        };
    }

    /// [REFERENCE]: NormalizeGenre
    /// [PURPOSE]: Normalizes genre aliases.
    private static string? NormalizeGenre(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value.Equals("science fiction", StringComparison.OrdinalIgnoreCase) ? "Sci-Fi" : value;
    }

    [GeneratedRegex(@"\bpdf\b", RegexOptions.IgnoreCase)]
    private static partial Regex PdfRegex();

    [GeneratedRegex(@"\bdocx\b|\bword\b", RegexOptions.IgnoreCase)]
    private static partial Regex DocxRegex();

    [GeneratedRegex(@"\btxt\b|\btext\b", RegexOptions.IgnoreCase)]
    private static partial Regex TxtRegex();

    [GeneratedRegex(@"\b(19|20)\d{2}\b")]
    private static partial Regex YearRegex();

    [GeneratedRegex(@"\b(pdf|docx|txt|document|file|attachment)\b", RegexOptions.IgnoreCase)]
    private static partial Regex FileMentionRegex();

    [GeneratedRegex(@"\b(movie|film|cinema)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MovieSignalRegex();

    [GeneratedRegex(@"\bimdb\b", RegexOptions.IgnoreCase)]
    private static partial Regex ImdbRegex();

    [GeneratedRegex(@"\bactor[s]?\b|\bcast\b|\bwho is in\b|\bwho acted in\b", RegexOptions.IgnoreCase)]
    private static partial Regex ActorsRegex();

    [GeneratedRegex(@"\bdirector\b|\bdirected by\b", RegexOptions.IgnoreCase)]
    private static partial Regex DirectorRegex();

    [GeneratedRegex(@"\bruntime\b|\bduration\b|\bhow long\b|\blength\b", RegexOptions.IgnoreCase)]
    private static partial Regex RuntimeRegex();

    [GeneratedRegex(@"\byear\b|\breleased\b|\brelease date\b|\bwhen was\b", RegexOptions.IgnoreCase)]
    private static partial Regex YearFieldRegex();

    [GeneratedRegex(@"\bgenre\b", RegexOptions.IgnoreCase)]
    private static partial Regex GenreFieldRegex();

    [GeneratedRegex(@"\bdescription\b|\bplot\b|\boverview\b|\bsynopsis\b|\bsummary\b", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionRegex();

    [GeneratedRegex(@"\bmood\b|\bvibe\b|\btone\b", RegexOptions.IgnoreCase)]
    private static partial Regex MoodRegex();

    [GeneratedRegex(@"\bweather\b|\bclimate\b", RegexOptions.IgnoreCase)]
    private static partial Regex WeatherRegex();

    [GeneratedRegex(@"\blanguage\b|\bspoken\b|\btongue\b", RegexOptions.IgnoreCase)]
    private static partial Regex LanguageRegex();

    [GeneratedRegex(@"\b(?:country|origin)\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$|\bwhich\s+country\s+is\s+(.+?)\s+from(?:\?+)?$|\bcountry\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex CountryQuestionRegex();

    [GeneratedRegex(@"\brating\b|\bscore\b|\bimdb rating\b|\bcritics\b", RegexOptions.IgnoreCase)]
    private static partial Regex RatingRegex();

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex QuoteRegex();

    [GeneratedRegex(@"\b(?:who\s+are\s+)?actors?\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ActorsQuestionRegex();

    [GeneratedRegex(@"\bdirector\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex DirectorsQuestionRegex();

    [GeneratedRegex(@"\bgenre\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex GenreQuestionRegex();

    [GeneratedRegex(@"\b(?:runtime|duration)\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex RuntimeQuestionRegex();

    [GeneratedRegex(@"\b(?:year|released|when was)\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex YearQuestionRegex();

    [GeneratedRegex(@"\b(?:description|plot|overview|synopsis|summary)\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionQuestionRegex();

    [GeneratedRegex(@"\b(?:language|spoken)\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex LanguageQuestionRegex();

    [GeneratedRegex(@"\b(?:rating|score|imdb rating)\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex RatingQuestionRegex();

    [GeneratedRegex(@"\bwhat\s+(?:do\s+you\s+)?know\s+about\s+(.+?)(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex KnowAboutRegex();

    [GeneratedRegex(@"\btell\s+me\s+about\s+(.+?)(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex TellMeAboutRegex();

    [GeneratedRegex(@"\b(?:show\s+me|give\s+me\s+details\s+about|details\s+about|info\s+about)\s+(.+?)(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ShowMeRegex();

    [GeneratedRegex(@"\bdetails\s+about\s+(.+?)(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex GiveMeDetailsRegex();

    [GeneratedRegex(@"\bsummary\s+of\s+(.+?)(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex SummaryOfRegex();

    [GeneratedRegex(@"\bexplain\s+(.+?)(?:\?+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ExplainRegex();

    [GeneratedRegex(@"\b(?:about|for|title)\s+(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex AboutRegex();

    [GeneratedRegex(@"\btitle\s+(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex TitleKeywordRegex();

    [GeneratedRegex(@"^(.+?)\s+(movie|film)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MovieSuffixRegex();

    [GeneratedRegex(@"\b(movie|film)\s+(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex MoviePrefixRegex();

    [GeneratedRegex(@"\b(movie|film|document|file)\b$", RegexOptions.IgnoreCase)]
    private static partial Regex NoiseWordsRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"(?:who\s+is\s+)?\b(actor|director)\s+(?:of|for|from)\s+(.+?)(?:\s+movie|\s+film)?\??$", RegexOptions.IgnoreCase)]
    private static partial Regex PersonQuestionRegex();

    [GeneratedRegex(@"\b(count|list|statistics|total)\b", RegexOptions.IgnoreCase)]
    private static partial Regex CountKeywordRegex();

    [GeneratedRegex(@"\b(dataset|database|language|languages|country|countries|documents|movies|support|pdf|docx|txt)\b", RegexOptions.IgnoreCase)]
    private static partial Regex DatasetKeywordRegex();
}