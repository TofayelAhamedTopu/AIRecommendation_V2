

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AIRecommendation.Core;

/// [REFERENCE]: OpenAIChat
/// [PURPOSE]: Defines OpenAIChat responsibilities and API surface.
public sealed class OpenAIChat(HttpClient http, OpenAIOptions opt)
{
    private readonly HttpClient _http = http;
    private readonly OpenAIOptions _opt = opt;

    /// [REFERENCE]: ChatAsync
    /// [PURPOSE]: Sends a single prompt to the OpenAI Chat Completion API with a strict system rule to only use the provided context.
    public async Task<string> ChatAsync(string prompt, CancellationToken ct)
    {
        var apiKey = Environment.GetEnvironmentVariable(_opt.ApiKeyEnvVar);
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException($"Missing env var: {_opt.ApiKeyEnvVar}");

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_opt.BaseUrl.TrimEnd('/')}/v1/chat/completions");

        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        const string systemRule =
            "You must answer ONLY using the provided CONTEXT from the dataset. "
            + "If the context does not contain the answer, reply exactly: "
            + "No information available in dataset.";

        req.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                model = _opt.ChatModel,
                messages = new[]
                {
                    new { role = "system", content = systemRule },
                    new { role = "user", content = prompt }
                },
                temperature = 0.0
            }),
            Encoding.UTF8,
            "application/json");

        using var resp = await _http.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException(body);

        using var doc = JsonDocument.Parse(body);

        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "";
    }
}