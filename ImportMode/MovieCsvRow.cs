namespace ImportMode;

/// [REFERENCE]: MovieCsvRow
/// [PURPOSE]: Model for movie metadata (IDs, ratings, years) and semantic text retrieval used by MovieCsvImporter.cs.
public sealed class MovieCsvRow
{
    public string MovieId { get; set; } = "";
    public string CombinedForEmbedding { get; set; } = "";
    public string URL { get; set; } = "";
    public string Year { get; set; } = "";
    public string IMDbRating { get; set; } = "";
    public string Runtime { get; set; } = "";
}