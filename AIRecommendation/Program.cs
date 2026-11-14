using AIRecommendation.Core;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

/// [REFERENCE]: Program
/// [PURPOSE]: Initializes configuration, database, tools, and runs the main console loop.

string[] banner =
[
    @"  ███╗   ██╗███████╗██╗  ██╗████████╗ ██████╗ ███████╗███╗   ██╗     █████╗ ██╗",
    @"  ████╗  ██║██╔════╝╚██╗██╔╝╚══██╔══╝██╔════╝ ██╔════╝████╗  ██║    ██╔══██╗██║",
    @"  ██╔██╗ ██║█████╗   ╚███╔╝    ██║   ██║  ███╗█████╗  ██╔██╗ ██║    ███████║██║",
    @"  ██║╚██╗██║██╔══╝   ██╔██╗    ██║   ██║   ██║██╔══╝  ██║╚██╗██║    ██╔══██║██║",
    @"  ██║ ╚████║███████╗██╔╝ ██╗   ██║   ╚██████╔╝███████╗██║ ╚████║    ██║  ██║██║",
    @"  ╚═╝  ╚═══╝╚══════╝╚═╝  ╚═╝   ╚═╝    ╚═════╝ ╚══════╝╚═╝  ╚═══╝    ╚═╝  ╚═╝╚═╝",
];

/// [REFERENCE]: FindRepoRoot
/// [PURPOSE]: Locates the repository root by searching parent directories for the solution file.
static string FindRepoRoot(string startDir)
{
    var dir = new DirectoryInfo(startDir);

    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "AIRecommendation.slnx")))
            return dir.FullName;

        dir = dir.Parent;
    }

    throw new DirectoryNotFoundException("Repo root not found (AIRecommendation.slnx missing).");
}

var consoleW = 100;
try { consoleW = Console.WindowWidth; } catch { }

Console.WriteLine();
foreach (var line in banner)
{
    var pad = Math.Max(0, (consoleW - line.Length) / 2);
    Console.WriteLine(new string(' ', pad) + line);
}

const string subtitle = "★  AI Recommendation (Console App)  ★";
{
    var pad = Math.Max(0, (consoleW - subtitle.Length) / 2);
    Console.WriteLine();
    Console.WriteLine(new string(' ', pad) + subtitle);
    Console.WriteLine();
}

Console.WriteLine("Type 'exit' to quit.");
Console.WriteLine();

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var opt = config.Get<AppOptions>() ?? new AppOptions();

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);

var finalConnStr = config.GetConnectionString("SqlServer");
if (string.IsNullOrWhiteSpace(finalConnStr))
{
    finalConnStr = Environment.GetEnvironmentVariable("SQLSERVER");
}

if (string.IsNullOrWhiteSpace(finalConnStr))
{
    Console.WriteLine("CRITICAL ERROR: No 'ConnectionStrings:SqlServer' found in appsettings.json or environment variables (SQLSERVER / ConnectionStrings__SqlServer)!");
    return;
}

var store = new DbStore(finalConnStr);
await store.EnsureSchemaAsync(CancellationToken.None);

using var http = new HttpClient
{
    Timeout = TimeSpan.FromSeconds(20)
};

var emb = new OpenAIEmbeddings(http, opt.OpenAI);

var historyDir = Path.Combine(repoRoot, "history");
Directory.CreateDirectory(historyDir);
var historyFile = Path.Combine(historyDir, "chat_history.json");

var tools = new Dictionary<string, ITool>(StringComparer.OrdinalIgnoreCase)
{
    ["Greeting"] = new GreetingTool(),
    ["RecommendDocuments"] = new RecommendDocumentsTool(emb, store, opt.TopN),
    ["ChatHistory"] = new ChatHistoryTool(),
    ["DatasetStats"] = new DatasetStatsTool(store, historyFile),
};

var router = new AgentRouter();

{
    var greeting = await tools["Greeting"].ExecuteAsync("", null, CancellationToken.None);
    if (!string.IsNullOrWhiteSpace(greeting))
    {
        Console.WriteLine(greeting);
        Console.WriteLine();
    }
}

var chatHistory = new List<ChatEntry>();

if (File.Exists(historyFile))
{
    try
    {
        var json = await File.ReadAllTextAsync(historyFile);
        var loaded = JsonSerializer.Deserialize<List<ChatEntry>>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (loaded is not null)
        {
            chatHistory = loaded;
            var realCount = chatHistory.Count(h => DatasetStatsTool.IsSubstantive(h.Content));

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[Loaded {realCount} messages from history]");
            Console.ResetColor();
            Console.WriteLine();
        }
    }
    catch
    {
    }
}

while (true)
{
    Console.Write("User: ");
    var input = Console.ReadLine()?.Trim() ?? string.Empty;

    if (input.Length == 0)
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    (string toolName, string intentText) = await AgentRouter.RouteAsync(input);

    if (!tools.TryGetValue(toolName, out var tool))
    {
        Console.WriteLine($"Unknown tool: {toolName}");
        Console.WriteLine();
        continue;
    }

    try
    {
        var historyContext = chatHistory.Select(x => new ChatEntry(x.Role, x.Content)).ToList();
        var result = await tool.ExecuteAsync(intentText, historyContext, CancellationToken.None);

        if (!string.IsNullOrWhiteSpace(result))
        {
            Console.WriteLine();
            Console.WriteLine($"NextGen_AI:\n{result}");
            Console.WriteLine();

            chatHistory.Add(new ChatEntry("user", input));
            chatHistory.Add(new ChatEntry("assistant", result));

            try
            {
                await File.WriteAllTextAsync(
                    historyFile,
                    JsonSerializer.Serialize(chatHistory, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch
            {
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine();
        Console.WriteLine("ERROR:");
        Console.WriteLine(ex.Message);
        Console.WriteLine();
    }
}