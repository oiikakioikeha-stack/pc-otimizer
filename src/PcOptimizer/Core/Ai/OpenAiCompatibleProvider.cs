using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace PcOptimizer.Core.Ai;

/// Qualquer API que siga o formato /chat/completions (OpenAI e compatíveis). Exige API key.
public sealed class OpenAiCompatibleProvider(string baseUrl, string model, string apiKey, HttpClient? http = null)
    : IAiProvider
{
    private readonly HttpClient _http = http ?? new HttpClient { Timeout = TimeSpan.FromMinutes(3) };

    public string DisplayName => $"API compatível com OpenAI ({model})";

    public async Task<string> CompleteAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct = default)
    {
        var body = new
        {
            model,
            messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray()
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/chat/completions")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new AiProviderException($"Não foi possível conectar à API em {baseUrl}.", ex);
        }

        using (response)
        {
            var json = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
                throw new AiProviderException($"A API respondeu {(int)response.StatusCode}: {Truncate(json)}");

            using var doc = JsonDocument.Parse(json);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return content ?? throw new AiProviderException("A API retornou uma resposta vazia.");
        }
    }

    private static string Truncate(string text) => text.Length <= 300 ? text : text[..300] + "…";
}
