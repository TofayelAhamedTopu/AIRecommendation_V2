
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AIRecommendation.Core;

/// [REFERENCE]: OpenAIEmbeddings
/// [PURPOSE]: Implements embedding generation against the OpenAI embeddings API.
public sealed class OpenAIEmbeddings(HttpClient http, OpenAIOptions opt) : IEmbeddingModel
{
    private readonly HttpClient _http = http;
    private readonly OpenAIOptions _opt = opt;

    public string ModelName => _opt.EmbeddingModel;

    /// [REFERENCE]: CreateAsync
    /// [PURPOSE]: Generates a single embedding vector for one input text.
    public async Task<float[]> CreateAsync(string text, CancellationToken ct)
    {
        var results = await CreateBatchAsync([text], ct);
        return results[0];
    }

    /// [REFERENCE]: CreateBatchAsync
    /// [PURPOSE]: Generates embedding vectors for multiple texts in one request.
    public async Task<List<float[]>> CreateBatchAsync(IEnumerable<string> texts, CancellationToken ct)
    {
        var apiKey = Environment.GetEnvironmentVariable(_opt.ApiKeyEnvVar);
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException($"Missing env var: {_opt.ApiKeyEnvVar}");

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_opt.BaseUrl.TrimEnd('/')}/v1/embeddings");

        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var body = new
        {
            model = _opt.EmbeddingModel,
            input = texts.ToArray(),
            dimensions = _opt.EmbeddingDimensions
        };

        req.Content = new StringContent(
            JsonSerializer.Serialize(body),
            Encoding.UTF8,
            "application/json");

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        var content = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException(content);

        using var doc = JsonDocument.Parse(content);
        var data = doc.RootElement.GetProperty("data");
        var results = new List<float[]>(data.GetArrayLength());

        foreach (var item in data.EnumerateArray())
        {
            var emb = item.GetProperty("embedding");
            var vector = new float[emb.GetArrayLength()];
            var i = 0;

            foreach (var value in emb.EnumerateArray())
                vector[i++] = value.GetSingle();

            results.Add(vector);
        }

        return results;
    }

    /// [REFERENCE]: ChatAsync
    /// [PURPOSE]: Optional chat helper kept for compatibility with old code paths.
    public async Task<string> ChatAsync(string prompt, CancellationToken ct)
    {
        var apiKey = Environment.GetEnvironmentVariable(_opt.ApiKeyEnvVar);
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException($"Missing env var: {_opt.ApiKeyEnvVar}");

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_opt.BaseUrl.TrimEnd('/')}/v1/chat/completions");

        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var body = new
        {
            model = _opt.ChatModel,
            messages = new[] { new { role = "user", content = prompt } },
            temperature = 0.2
        };

        req.Content = new StringContent(
            JsonSerializer.Serialize(body),
            Encoding.UTF8,
            "application/json");

        using var resp = await _http.SendAsync(req, ct);
        var content = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException(content);

        using var doc = JsonDocument.Parse(content);
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;
    }

    /// [REFERENCE]: ChatWithHistoryAsync
    /// [PURPOSE]: Optional compatibility helper for old history-based chat calls.
    public async Task<string> ChatWithHistoryAsync(IEnumerable<(string Role, string Content)> messages, CancellationToken ct)
    {
        var apiKey = Environment.GetEnvironmentVariable(_opt.ApiKeyEnvVar);
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException($"Missing env var: {_opt.ApiKeyEnvVar}");

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_opt.BaseUrl.TrimEnd('/')}/v1/chat/completions");

        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var msgs = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray();

        var body = new
        {
            model = _opt.ChatModel,
            messages = msgs,
            temperature = 0.2
        };

        req.Content = new StringContent(
            JsonSerializer.Serialize(body),
            Encoding.UTF8,
            "application/json");

        using var resp = await _http.SendAsync(req, ct);
        var content = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException(content);

        using var doc = JsonDocument.Parse(content);
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;
    }
}