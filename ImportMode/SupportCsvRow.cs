namespace ImportMode;

/// [REFERENCE]: SupportCsvRow
/// [PURPOSE]: Maps a single row from 'support_questions.csv' for the AI's knowledge base.
public sealed class SupportCsvRow
{
    public string QuestionId { get; set; } = string.Empty;
    public string URL { get; set; } = string.Empty;

    [CsvHelper.Configuration.Attributes.Name("combined_for_embedding")]
    public string CombinedForEmbedding { get; set; } = string.Empty;
}
