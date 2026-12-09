using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PcOptimizer.Core.Settings;

public sealed class AppSettings
{
    /// "ollama" (local, sem chave) ou "openai" (API compatível, exige chave).
    public string Provider { get; set; } = "ollama";
    public string OllamaUrl { get; set; } = "http://localhost:11434";
    public string OllamaModel { get; set; } = "qwen2.5-coder:7b";
    public string OpenAiBaseUrl { get; set; } = "https://api.openai.com/v1";
    public string OpenAiModel { get; set; } = "gpt-4o-mini";
    public int MonitorIntervalSeconds { get; set; } = 2;

    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PcOptimizer");

    private static string FilePath => Path.Combine(DataDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch (JsonException)
        {
            // Arquivo corrompido: usa os padrões sem apagar nada.
        }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}

/// Guarda a API key criptografada para o usuário atual do Windows (DPAPI).
public static class ApiKeyStore
{
    private static string FilePath => Path.Combine(AppSettings.DataDirectory, "apikey.bin");

    public static bool Exists() => File.Exists(FilePath);

    public static void Save(string apiKey)
    {
        Directory.CreateDirectory(AppSettings.DataDirectory);
        var protectedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(apiKey), null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(FilePath, protectedBytes);
    }

    public static string? Load()
    {
        if (!Exists())
            return null;
        try
        {
            var bytes = ProtectedData.Unprotect(File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (CryptographicException)
        {
            // Gravada por outro usuário ou corrompida: trata como ausente.
            return null;
        }
    }

    public static void Delete()
    {
        if (Exists())
            File.Delete(FilePath);
    }
}
