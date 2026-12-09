using System.Net.Http.Json;

namespace PcOptimizer.Core.Ai;

/// Modelo open source rodando localmente via Ollama (https://ollama.com). Não precisa de chave.
public sealed class OllamaProvider(string baseUrl, string model, HttpClient? http = null) : IAiProvider
{
    private readonly HttpClient _http = http ?? new HttpClient { Timeout = TimeSpan.FromMinutes(5) };

    public string DisplayName => $"Ollama local ({model})";

    public async Task<string> CompleteAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct = default)
    {
        var body = new
        {
            model,
            stream = false,
            messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray()
        };

        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync($"{baseUrl.TrimEnd('/')}/api/chat", body, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new AiProviderException(
                $"Não foi possível conectar ao Ollama em {baseUrl}. Instale-o em ollama.com, deixe-o em execução e baixe o modelo com: ollama pull {model}",
                ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            throw new AiProviderException($"Ollama respondeu {(int)response.StatusCode}: {text}");
        }

        var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken: ct);
        return result?.Message?.Content ?? throw new AiProviderException("Resposta vazia do Ollama.");
    }

    private sealed record OllamaChatResponse(OllamaMessage? Message);
    private sealed record OllamaMessage(string? Role, string? Content);
}
