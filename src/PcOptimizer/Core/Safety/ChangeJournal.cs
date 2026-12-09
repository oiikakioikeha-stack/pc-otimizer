using System.Text.Json;
using PcOptimizer.Core.Settings;

namespace PcOptimizer.Core.Safety;

/// Registro de toda alteração feita pelo app, em JSON Lines em %LOCALAPPDATA%\PcOptimizer.
public sealed record JournalEntry(
    DateTime Timestamp,
    string Area,
    string Action,
    string Target,
    string? Before,
    string? After,
    bool Reversible);

public static class ChangeJournal
{
    private static string FilePath => Path.Combine(AppSettings.DataDirectory, "journal.jsonl");

    public static void Append(JournalEntry entry)
    {
        Directory.CreateDirectory(AppSettings.DataDirectory);
        File.AppendAllText(FilePath, JsonSerializer.Serialize(entry) + Environment.NewLine);
    }

    public static IReadOnlyList<JournalEntry> ReadAll()
    {
        var list = new List<JournalEntry>();
        if (!File.Exists(FilePath))
            return list;

        foreach (var line in File.ReadLines(FilePath))
        {
            try
            {
                var entry = JsonSerializer.Deserialize<JournalEntry>(line);
                if (entry is not null)
                    list.Add(entry);
            }
            catch (JsonException)
            {
                // Linha inválida: ignora sem perder o restante do histórico.
            }
        }
        return list;
    }
}
