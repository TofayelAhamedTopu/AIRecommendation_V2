using System.Reflection;
using Microsoft.Extensions.Logging;

namespace ImportMode;

/// [REFERENCE]: DaenetDocumentParser
/// [PURPOSE]: Uses native OCR (Tesseract/Leptonica) for PDF/Docx and falls back to raw text for .txt files.
public sealed class DaenetDocumentParser : IDocumentParser
{
    private readonly object? _parser;
    public bool HasNativeOcrSupport => _parser != null;

    /// [REFERENCE]: DaenetDocumentParser constructor
    /// [PURPOSE]: Initializes the native parser and logger factory; handles missing DLLs gracefully.
    public DaenetDocumentParser()
    {
        try
        {
            var loggerFactory = LoggerFactory.Create(builder => { });

            var config = new Daenet.DocumentParser.DocumentParserConfig
            {
                OcrParserConfig = new Daenet.DocumentParser.DocumentParsers.OcrParserConfig
                {
                    TessarectFilePath = AppContext.BaseDirectory,
                    // OcrParserLanguage = "eng" // Removed as per instruction
                }
            };

            var parserAssembly = typeof(Daenet.DocumentParser.Parser).Assembly;

            var factoryType = parserAssembly.GetType(
                "Daenet.DocumentParser.TessDataProvider.TessDataProviderFactory",
                throwOnError: true);

            var factoryInstance = Activator.CreateInstance(factoryType!, nonPublic: true)
                ?? throw new InvalidOperationException("Could not create TessDataProviderFactory.");

            var parserType = typeof(Daenet.DocumentParser.Parser);

            _parser = Activator.CreateInstance(
                parserType,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                args: [config, loggerFactory, factoryInstance],
                culture: null
            );
        }
        catch (Exception ex)
        {
            // Fail gracefully if native DLLs (Tesseract/Leptonica) are missing
            _parser = null;
            System.Diagnostics.Debug.WriteLine($"DaenetDocumentParser OCR initialization failed: {ex.Message}");
        }
    }

    /// [REFERENCE]: CanParse
    /// [PURPOSE]: Determines if the file extension is supported for text extraction (PDF, DOCX, TXT).
    public bool CanParse(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        return extension.Equals(".txt", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".docx", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
    }

    /// [REFERENCE]: ExtractTextAsync
    /// [PURPOSE]: Orchestrates text extraction; uses native OCR for PDF/DOCX and basic file IO for TXT files.
    public async Task<string> ExtractTextAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Document file not found.", filePath);

        if (_parser == null)
        {
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".txt")
            {
                return await File.ReadAllTextAsync(filePath);
            }
            throw new InvalidOperationException(
                "Native OCR libraries (Tesseract/Leptonica) are missing. " +
                "Only .txt files can be parsed in this mode. Please run 'setup-native-libs.ps1'.");
        }

        var parseMethod = _parser.GetType().GetMethod(
            "ParseFileAsync",
            BindingFlags.Public | BindingFlags.Instance,
            binder: null,
            types: [typeof(string)],
            modifiers: null) ?? throw new MissingMethodException("ParseFileAsync(string) was not found on Daenet.DocumentParser.Parser.");

        var taskObj = parseMethod.Invoke(_parser, [filePath])
                     ?? throw new InvalidOperationException("ParseFileAsync returned null.");

        if (taskObj is not Task<string> parseTask)
            throw new InvalidOperationException("ParseFileAsync did not return Task<string>.");

        var result = await parseTask;
        return result?.Trim() ?? string.Empty;
    }
}