using Microsoft.Win32;
using PcOptimizer.Core.Safety;

namespace PcOptimizer.Core.Startup;

public sealed record StartupEntry(string Name, string Command, string Source, bool Enabled)
{
    public string StatusText => Enabled ? "Ativo" : "Desativado";
}

/// Lista e alterna itens de inicialização usando o mesmo mecanismo do Gerenciador de Tarefas
/// (StartupApproved). Desativar não apaga a entrada: é reversível.
public static class StartupManager
{
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public static IReadOnlyList<StartupEntry> List()
    {
        var result = new List<StartupEntry>();
        foreach (var (root, label) in new[] { (Registry.CurrentUser, "HKCU"), (Registry.LocalMachine, "HKLM") })
        {
            using var run = root.OpenSubKey(RunPath);
            if (run is null)
                continue;

            using var approved = root.OpenSubKey(ApprovedPath);
            foreach (var name in run.GetValueNames())
            {
                var command = run.GetValue(name)?.ToString() ?? string.Empty;
                var approval = approved?.GetValue(name) as byte[];
                result.Add(new StartupEntry(name, command, label, IsEnabled(approval)));
            }
        }
        return result;
    }

    /// Primeiro byte par = ativo (0x02); ímpar = desativado (0x03). Sem valor = padrão (ativo).
    private static bool IsEnabled(byte[]? approval) =>
        approval is null || approval.Length == 0 || (approval[0] & 1) == 0;

    public static void SetEnabled(StartupEntry entry, bool enabled)
    {
        var root = entry.Source == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
        if (root == Registry.LocalMachine && !AdminHelper.IsAdministrator())
            throw new UnauthorizedAccessException(
                "Alterar itens de inicialização do sistema (HKLM) exige executar como administrador.");

        using var key = root.CreateSubKey(ApprovedPath, writable: true);
        var before = key.GetValue(entry.Name) as byte[];
        var beforeText = before is null ? "padrão do Windows" : Convert.ToHexString(before);

        if (enabled)
        {
            // Remover a substituição devolve o item ao padrão (ativo).
            key.DeleteValue(entry.Name, throwOnMissingValue: false);
        }
        else
        {
            var value = new byte[12];
            value[0] = 0x03;
            key.SetValue(entry.Name, value, RegistryValueKind.Binary);
        }

        ChangeJournal.Append(new JournalEntry(
            DateTime.Now,
            "Inicialização",
            enabled ? "Ativado" : "Desativado",
            $"{entry.Source}\\{entry.Name}",
            beforeText,
            enabled ? "padrão do Windows" : "bloqueado (StartupApproved)",
            Reversible: true));
    }
}
