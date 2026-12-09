namespace PcOptimizer.Core.Ai;

public sealed record ChatMessage(string Role, string Content);

/// Abstração de provedor: o app não depende de um modelo específico.
public interface IAiProvider
{
    string DisplayName { get; }
    Task<string> CompleteAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct = default);
}

public sealed class AiProviderException(string message, Exception? inner = null)
    : Exception(message, inner);
