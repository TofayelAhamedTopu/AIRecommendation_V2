/// [REFERENCE]: WebAPI/Program.cs entry point.
/// [PURPOSE]: Configures the ASP.NET Core web host, dependency injection, and request pipeline for the Recommendation API.
using AIRecommendation;
using AIRecommendation.Core;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// Load configuration
var config = builder.Configuration;
var opt = config.Get<AppOptions>() ?? new AppOptions();

// Prioritize standard ConnectionStrings section, then environment variables, then AppOptions.
var connectionString = config.GetConnectionString("SqlServer");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = Environment.GetEnvironmentVariable("SQLSERVER")
        ?? Environment.GetEnvironmentVariable("TEST_SQLSERVER")
        ?? opt.DbConnectionString;
}

// Initialize Services
var dbStore = new DbStore(connectionString);
builder.Services.AddSingleton(dbStore);

var httpClient = new HttpClient();
builder.Services.AddSingleton(httpClient);

var embeddings = new OpenAIEmbeddings(httpClient, opt.OpenAI);
builder.Services.AddSingleton(embeddings);

// Locates the repository root by looking for the solution file in parent directories.
/// [REFERENCE]: FindRepoRoot method.
/// [PURPOSE]: Locates the repository root by looking for the solution file in parent directories.
static string FindRepoRoot(string startDir)
{
    var dir = new DirectoryInfo(startDir);
    while (dir != null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "AIRecommendation.slnx")))
            return dir.FullName;
        dir = dir.Parent;
    }
    return startDir; // Fallback
}

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var historyFilePath = Path.Combine(repoRoot, "history", "chat_history.json");
builder.Services.AddSingleton(historyFilePath);

// Register Tools
var tools = new Dictionary<string, ITool>(StringComparer.OrdinalIgnoreCase)
{
    ["Greeting"] = new GreetingTool(),
    ["RecommendDocuments"] = new RecommendDocumentsTool(embeddings, dbStore, opt.TopN),
    ["ChatHistory"] = new ChatHistoryTool(),
    ["DatasetStats"] = new DatasetStatsTool(dbStore, historyFilePath),
};
builder.Services.AddSingleton(tools);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
