namespace ImportMode;

/// [REFERENCE]: IDocumentParser
/// [PURPOSE]: Defines the contract for parsing text from various document formats for the knowledge base.
public interface IDocumentParser
{
    /// [REFERENCE]: CanParse
    /// [PURPOSE]: Returns true if the parser supports the given file extension (e.g., .pdf).
    bool CanParse(string extension);

    /// [REFERENCE]: ExtractTextAsync
    /// [PURPOSE]: Extracts raw text from the specified file path asynchronously.
    Task<string> ExtractTextAsync(string filePath);
}