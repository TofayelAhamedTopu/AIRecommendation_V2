
using System.Text;
using System.Text.RegularExpressions;

namespace AIRecommendation.Core
{

    /// [REFERENCE]: Chunker
    /// [PURPOSE]: Provides advanced text chunking with 5% sentence-level overlap and whitespace normalization to prepare text for LLM context windows.
    public partial class Chunker
    {
        private const string PARA_TOKEN = "\u241D";
        private readonly double _cOverlappPct = 0.05;

        /// [REFERENCE]: ChunkText
        /// [PURPOSE]: Splits raw text into manageable pieces while preserving sentence boundaries and applying overlap.
        public List<string> ChunkText(string text, int chunkSize)
        {
            if (string.IsNullOrWhiteSpace(text))
                return [];

            // Tokenize text into sentences and paragraph markers
            var tokens = ToParagraphSentenceTokens(text);

            var chunks = new List<string>();

            // Current list of tokens in the current chunk
            var current = new List<object>();
            int currentLen = 0;
            int overlapTarget = Math.Max(0, (int)(chunkSize * _cOverlappPct));

            foreach (var tok in tokens)
            {
                int tokLen = TokenLength(tok);

                // If adding this token would exceed the chunk size, finalize current chunk
                if (currentLen > 0 && currentLen + tokLen > chunkSize)
                {
                    chunks.Add(JoinTokens(current));

                    // Prepare overlap tokens (from end of current chunk)
                    var overlap = new List<object>();
                    int acc = 0;
                    for (int i = current.Count - 1; i >= 0 && acc < overlapTarget; i--)
                    {
                        overlap.Insert(0, current[i]);
                        acc += TokenLength(current[i]);
                    }

                    current = overlap;
                    currentLen = acc;
                }

                current.Add(tok);
                currentLen += tokLen;
            }

            // Add remaining tokens as the last chunk
            if (current.Count > 0)
                chunks.Add(JoinTokens(current));

            return chunks;
        }

        /// [REFERENCE]: ToParagraphSentenceTokens
        /// [PURPOSE]: Normalizes line endings, removes hyphens, and tokenizes raw text into sentences/paragraphs.
        private static List<object> ToParagraphSentenceTokens(string raw)
        {
            //-- Normalize line endings
            string text = raw.Replace("\r\n", "\n").Replace('\r', '\n');
            //-- Remove hyphenation across line breaks (e.g., "hyphen-\nated")
            text = HyphenLineBreakRegex().Replace(text, "");
            //-- Remove soft hyphen
            text = text.Replace("\u00AD", "");
            //-- Remove whitespace around line breaks
            text = WhitespaceAroundLineBreakRegex().Replace(text, "\n");

            //-- Unique marker for paragraph breaks
            const string SENTINEL = "\u241E";
            //-- Replace multiple newlines with sentinel
            text = MultiNewlineRegex().Replace(text, SENTINEL);
            //-- Replace single newlines with space
            text = text.Replace("\n", " ");
            //-- Normalize spaces
            text = MultiWhitespaceRegex().Replace(text, " ");
            text = text.Trim();

            var paragraphs = text.Length == 0 ? [] : text.Split(SENTINEL);
            var tokens = new List<object>();

            for (int p = 0; p < paragraphs.Length; p++)
            {
                string para = paragraphs[p].Trim();
                // If paragraph is empty, add PARA_TOKEN only if not the last paragraph
                if (para.Length == 0)
                {
                    if (p < paragraphs.Length - 1) tokens.Add(PARA_TOKEN);
                    continue;
                }

                // Split paragraph into sentences using punctuation followed by whitespace
                var sentences = SplitSentencesRegex().Split(para)
                                     .Where(s => !string.IsNullOrWhiteSpace(s))
                                     .Select(CleanSentence)
                                     .ToList();

                foreach (var s in sentences)
                    tokens.Add(s);
                // Add PARA_TOKEN between paragraphs
                if (p < paragraphs.Length - 1)
                    tokens.Add(PARA_TOKEN);
            }
            // Remove consecutive duplicate paragraph tokens
            CollapseDuplicateParas(tokens);

            // Remove leading and trailing paragraph tokens
            if (tokens.Count > 0 && tokens[0] is string s0 && s0 == PARA_TOKEN) tokens.RemoveAt(0);
            if (tokens.Count > 0 && tokens[^1] is string sN && sN == PARA_TOKEN) tokens.RemoveAt(tokens.Count - 1);

            return tokens;
        }

        /// [REFERENCE]: CleanSentence
        /// [PURPOSE]: Cleans a single sentence by normalizing whitespace and fixing punctuation spacing.
        private static string CleanSentence(string s)
        {
            var t = MultiWhitespaceRegex().Replace(s, " ").Trim();
            // Remove spaces *before* punctuation but do NOT enforce any after.
            t = PunctuationSpacingRegex().Replace(t, "$1");
            return t.Trim();
        }

        /// [REFERENCE]: CollapseDuplicateParas
        /// [PURPOSE]: Removes back-to-back paragraph markers to prevent empty vertical space.
        private static void CollapseDuplicateParas(List<object> tokens)
        {
            for (int i = tokens.Count - 2; i >= 0; i--)
            {
                if (tokens[i] is string a && a == PARA_TOKEN &&
                    tokens[i + 1] is string b && b == PARA_TOKEN)
                {
                    tokens.RemoveAt(i + 1);
                }
            }
        }

        /// [REFERENCE]: TokenLength
        /// [PURPOSE]: Returns the character length of a token (sentences or paragraph tokens).
        private static int TokenLength(object tok)
        {
            if (tok is string s)
                return s == PARA_TOKEN ? 1 : s.Length;
            return 0;
        }

        /// [REFERENCE]: JoinTokens
        /// [PURPOSE]: Aggregates tokens into a final string, ensuring correct spacing and formatting.
        private static string JoinTokens(List<object> tokens)
        {
            var sb = new StringBuilder();

            foreach (var tok in tokens)
            {
                if (tok is string s)
                {
                    if (s == PARA_TOKEN)
                    {
                        // Trim trailing space before adding paragraph break
                        while (sb.Length > 0 && sb[^1] == ' ') sb.Length--;
                        if (sb.Length == 0 || sb[^1] != '\n') sb.Append('\n');
                    }
                    else
                    {
                        // Add space if not at beginning or after newline
                        if (sb.Length > 0 && sb[^1] != '\n' && sb[^1] != ' ')
                            sb.Append(' ');
                        sb.Append(s);
                    }
                }
            }

            // Final whitespace cleanup
            var result = sb.ToString();
            result = MultiWhitespaceRegex().Replace(result, " ");
            result = NewlineCleanupRegex().Replace(result, "\n");
            result = ConsecutiveNewlineCleanupRegex().Replace(result, "\n");
            return result.Trim();
        }

        [GeneratedRegex(@"(?<=[A-Za-zÄÖÜäöüß])-\s*\n\s*(?=[A-Za-zÄÖÜäöüß])")]
        private static partial Regex HyphenLineBreakRegex();

        [GeneratedRegex(@"[ \t]*\n[ \t]*")]
        private static partial Regex WhitespaceAroundLineBreakRegex();

        [GeneratedRegex(@"\n{2,}")]
        private static partial Regex MultiNewlineRegex();

        [GeneratedRegex(@"[ \t]{2,}")]
        private static partial Regex MultiWhitespaceRegex();

        [GeneratedRegex(@"(?<=[\.!\?])\s+")]
        private static partial Regex SplitSentencesRegex();

        [GeneratedRegex(@"\s+([,;:\.\!\?\)])")]
        private static partial Regex PunctuationSpacingRegex();

        [GeneratedRegex(@" *\n *")]
        private static partial Regex NewlineCleanupRegex();

        [GeneratedRegex(@"\n{2,}")]
        private static partial Regex ConsecutiveNewlineCleanupRegex();
    }
}