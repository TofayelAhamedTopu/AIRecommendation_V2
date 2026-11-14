namespace ImportMode;

/// [REFERENCE]: ParserRegistry
/// [PURPOSE]: Maintains a list of supported document parsers (PDF, Docx, Txt) and routes files to the correct handler.
public sealed class ParserRegistry
{
    private readonly IReadOnlyList<IDocumentParser> _parsers =
    [
        new DaenetDocumentParser()
    ];

    /// [REFERENCE]: Resolve
    /// [PURPOSE]: Selects the appropriate parser based on file extension for the given document.
    public IDocumentParser? Resolve(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        return _parsers.FirstOrDefault(p => p.CanParse(extension));
    }
}