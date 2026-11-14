namespace ImportMode;

/// [REFERENCE]: MovieCsvMap
/// [PURPOSE]: Internal CsvHelper mapping for MovieCsvRow that normalizes diverse CSV header names to a consistent internal model.
/// "global::" forces the CsvHelper NuGet package's ClassMap, so Map(...) is always available.
public sealed class MovieCsvMap : global::CsvHelper.Configuration.ClassMap<MovieCsvRow>
{
    /// [REFERENCE]: MovieCsvMap constructor
    /// [PURPOSE]: Configures field mapping and handles multiple header aliases for movie records.
    public MovieCsvMap()
    {
        Map(m => m.MovieId).Name("MovieId", "IMDB_ID", "imdb_id", "movieid");

        // CSV column: combined_for_embedding
        Map(m => m.CombinedForEmbedding).Name("combined_for_embedding", "CombinedForEmbedding", "combined");

        Map(m => m.URL).Name("URL", "Url", "url");

        Map(m => m.Year).Name("Year", "year").Optional();
        Map(m => m.IMDbRating).Name("IMDb Rating", "imdb rating", "imdb_rating").Optional();
        Map(m => m.Runtime).Name("Runtime (mins)", "runtime (mins)", "runtime").Optional();
    }
}