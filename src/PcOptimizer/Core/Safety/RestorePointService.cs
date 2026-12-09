using System.Management;

namespace PcOptimizer.Core.Safety;

public static class RestorePointService
{
    /// Cria um ponto de restauração do sistema. Exige administrador e Proteção do Sistema ativa.
    public static bool TryCreate(string description, out string? error)
    {
        error = null;

        if (!AdminHelper.IsAdministrator())
        {
            error = "é necessário executar o aplicativo como administrador.";
            return false;
        }

        try
        {
            using var cls = new ManagementClass(new ManagementPath(@"root\default:SystemRestore"));
            var inParams = cls.GetMethodParameters("CreateRestorePoint");
            inParams["Description"] = description;
            inParams["RestorePointType"] = 12;   // MODIFY_SETTINGS
            inParams["EventType"] = 100;         // BEGIN_SYSTEM_CHANGE

            var result = cls.InvokeMethod("CreateRestorePoint", inParams, null);
            var code = Convert.ToUInt32(result["ReturnValue"]);
            if (code == 0)
            {
                ChangeJournal.Append(new JournalEntry(DateTime.Now, "Sistema", "Ponto de restauração",
                    "CreateRestorePoint", null, description, false));
                return true;
            }

            error = $"código {code}. O Windows limita a frequência de pontos de restauração e exige Proteção do Sistema ativa.";
            return false;
        }
        catch (ManagementException ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
