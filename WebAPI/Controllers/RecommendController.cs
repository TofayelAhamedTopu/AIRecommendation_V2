using Microsoft.AspNetCore.Mvc;
using AIRecommendation;
using AIRecommendation.Core;
using System.Text.Json;

namespace WebAPI.Controllers
{
    /// [REFERENCE]: RecommendController
    /// [PURPOSE]: Provides the primary API endpoint for the Recommendation Agent.
    [ApiController]
    [Route("api/[controller]")]
    public class RecommendController(Dictionary<string, ITool> tools, string historyFilePath) : ControllerBase
    {
        private readonly string _historyFilePath = historyFilePath;
        private readonly Dictionary<string, ITool> _tools = tools;

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
        private static readonly JsonSerializerOptions IndentedJsonOptions = new() { WriteIndented = true };

        /// [REFERENCE]: Get method.
        /// [PURPOSE]: Handles incoming HTTP GET requests, routes queries through the AgentRouter, and returns the tool's execution result.
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string query, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(query))
                return BadRequest("Query cannot be empty.");

            try
            {
                var (toolName, intentText) = await AgentRouter.RouteAsync(query);

                if (!_tools.TryGetValue(toolName, out var tool))
                {
                    return Ok("I'm sorry, I don't know how to help with that yet.");
                }

                // Load existing history to provide context to tools
                var history = await LoadHistoryAsync(ct);

                // Execute tool with context
                var result = await tool.ExecuteAsync(intentText, history, ct);

                // Save to history (Skip for system/internal queries / greetings)
                if (DatasetStatsTool.IsSubstantive(query))
                {
                    await AppendToHistoryAsync(query, result, ct);
                }

                return Ok(result);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        /// [REFERENCE]: LoadHistoryAsync method.
        /// [PURPOSE]: Reads the history file and returns a list of chat entries.
        private async Task<List<ChatEntry>> LoadHistoryAsync(CancellationToken ct)
        {
            try
            {
                if (!System.IO.File.Exists(_historyFilePath))
                    return [];

                var json = await System.IO.File.ReadAllTextAsync(_historyFilePath, ct);
                return JsonSerializer.Deserialize<List<ChatEntry>>(json, JsonOptions) ?? [];
            }
            catch
            {
                return [];
            }
        }

        /// [REFERENCE]: AppendToHistoryAsync method.
        /// [PURPOSE]: Persists user and assistant messages to the global chat history JSON file.
        private async Task AppendToHistoryAsync(string userMsg, string aiMsg, CancellationToken ct)
        {
            try
            {
                var history = await LoadHistoryAsync(ct);

                history.Add(new ChatEntry("user", userMsg));
                history.Add(new ChatEntry("assistant", aiMsg));

                var updatedJson = JsonSerializer.Serialize(history, IndentedJsonOptions);
                var dir = Path.GetDirectoryName(_historyFilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                await System.IO.File.WriteAllTextAsync(_historyFilePath, updatedJson, ct);
            }
            catch { }
        }
    }
}
