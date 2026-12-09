using PcOptimizer.Core.Settings;

namespace PcOptimizer.Core.Ai;

public static class ProviderFactory
{
    public static IAiProvider Create(AppSettings settings)
    {
        if (settings.Provider == "openai")
        {
            var key = ApiKeyStore.Load();
            if (string.IsNullOrWhiteSpace(key))
                throw new AiProviderException("Nenhuma API key configurada. Adicione-a em Configurações ou use o Ollama local.");

            return new OpenAiCompatibleProvider(settings.OpenAiBaseUrl, settings.OpenAiModel, key);
        }

        return new OllamaProvider(settings.OllamaUrl, settings.OllamaModel);
    }
}
