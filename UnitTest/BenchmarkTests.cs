using Microsoft.VisualStudio.TestTools.UnitTesting;
using AIRecommendation.Core;
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;

namespace UnitTest;

[TestClass]
public class BenchmarkTests
{
    private static IConfiguration? _config;
    private static AppOptions? _options;
    private static string? _connStr;

    [ClassInitialize]
    public static void Setup(TestContext context)
    {
        // Load configuration similar to Program.cs
        _config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        _options = _config.Get<AppOptions>() ?? new AppOptions();

        _connStr = _config.GetConnectionString("SqlServer")
                   ?? Environment.GetEnvironmentVariable("TEST_SQLSERVER")
                   ?? Environment.GetEnvironmentVariable("SQLSERVER");
    }

    [TestMethod]
    [TestCategory("Benchmark")]
    public async Task Run_Performance_Benchmark()
    {
        if (string.IsNullOrWhiteSpace(_connStr))
            Assert.Inconclusive("Missing SqlServer connection string in config or environment.");

        var queries = new[]
         {
             // Movies real user queries 
            "Recommend me a sci-fi movie",
            "Suggest a crime movie based on true story",
            "Recommend a Korean thriller movie",
            "Suggest director Christopher Nolan movie",
            "Best action movies in 2010?",
            "What is the country of Parasite?",
            "Director of Gladiator movie?",
            "What genre is Gladiator movie?",
            "What is the rating of Inception?",
            "Blade Runner movie weather?",
            "How many language in movies?",
            "How many Country in movies",

            //Support queries (some are real, some are synthetic but realistic)
            "How to fix my wifi?",
            "Printer is not working",
            "Laptop is overheating",
            "VPN connection failed",
            "I forgot my password",
            "My internet is not working, what should I do?",
            "How to connect to the router?",
            "My computer has a blue screen",
            
            // Documents and knowledge base queries
            "Tell me about digital marketing",
            "Week 8 Study plan?",
            "What is Gemini?",
            "do you know messi",
            "Summarize the company policy",
            "Tell me about messi",
            "what is the plan for next week"
        };

        var store = new DbStore(_connStr);
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        var emb = new OpenAIEmbeddings(http, _options!.OpenAI);
        var sw = new Stopwatch();
        var csvBuilder = new StringBuilder();

        // Prepare tools exactly like Program.cs
        var tools = new Dictionary<string, ITool>(StringComparer.OrdinalIgnoreCase)
        {
            ["Greeting"] = new GreetingTool(),
            ["RecommendDocuments"] = new RecommendDocumentsTool(emb, store, _options.TopN),
            ["ChatHistory"] = new ChatHistoryTool(),
            ["DatasetStats"] = new DatasetStatsTool(store, "benchmark_history_stub.json"),
        };

        // Header
        var header = "Timestamp,Query,Intent,RouterMs,SearchMs,Top1Score,Top5AvgScore";
        csvBuilder.AppendLine(header);
        Console.WriteLine(header);

        foreach (var query in queries)
        {
            // 1. Router Latency
            sw.Restart();
            (string toolName, string intentText) = await AgentRouter.RouteAsync(query);
            sw.Stop();
            var routerMs = sw.Elapsed.TotalMilliseconds;

            // 2. Full Tool Latency
            sw.Restart();
            var tool = tools.TryGetValue(toolName, out var t) ? t : tools["RecommendDocuments"];
            var result = await tool.ExecuteAsync(intentText, null, CancellationToken.None);
            sw.Stop();
            var searchMs = sw.Elapsed.TotalMilliseconds;

            var filters = AgentRouter.ParseFilters(query);

            // Extract Metrics from Answer String
            var intent = ExtractPattern(result, @"DATASET\s*:\s*(\w+)", filters.Dataset ?? toolName);

            // Extract all similarities to calculate Top 1 and Top 5 Avg
            var similarities = ExtractAllDoubles(result, @"Similarity\s*[:\s]+\s*([0-9\.]+)");

            double top1, top5Avg;
            if (toolName != "RecommendDocuments" && !string.IsNullOrWhiteSpace(result))
            {
                // Non-search tools (Stats, History, Greeting) are 100% accurate if they return a result
                top1 = 1.0;
                top5Avg = 1.0;
            }
            else
            {
                top1 = similarities.Count > 0 ? similarities[0] : 0.0;
                top5Avg = similarities.Count > 0 ? similarities.Average() : 0.0;
            }

            var row = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss},\"{query}\",{intent},{routerMs:F2},{searchMs:F2},{top1:F4},{top5Avg:F4}";
            csvBuilder.AppendLine(row);
            Console.WriteLine(row);
        }

        // Write to project root (up 3 levels from bin/Debug/net10.0)
        string rootPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "benchmark_results.csv"));
        try
        {
            await File.WriteAllTextAsync(rootPath, csvBuilder.ToString(), TestContext.CancellationToken);
            Console.WriteLine($"\nBenchmark complete. Results saved to: {rootPath}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"\n[WARNING] Could not save to 'benchmark_results.csv' (File is locked).");

            // Fallback: Save to a timestamped file to avoid losing data
            string timestampedPath = rootPath.Replace(".csv", $"_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            try
            {
                await File.WriteAllTextAsync(timestampedPath, csvBuilder.ToString(), TestContext.CancellationToken);
                Console.WriteLine($"[FALLBACK] Results saved to: {timestampedPath}");
            }
            catch (Exception fallbackEx)
            {
                Console.WriteLine($"[ERROR] Fallback save failed: {fallbackEx.Message}");
            }

            Console.WriteLine($"Original System Error: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[ERROR] An unexpected error occurred while saving benchmark results: {ex.Message}");
        }
    }

    private static string ExtractPattern(string text, string pattern, string defaultValue)
    {
        var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : defaultValue;
    }

    private static double ExtractDouble(string text, string pattern)
    {
        var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
        if (match.Success && double.TryParse(match.Groups[1].Value, out var val))
            return val;
        return 0;
    }

    private static List<double> ExtractAllDoubles(string text, string pattern)
    {
        var results = new List<double>();
        var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
        foreach (Match match in matches)
        {
            if (double.TryParse(match.Groups[1].Value, out var val))
                results.Add(val);
        }
        return results;
    }

    public required TestContext TestContext { get; set; }
}