using System.Text;
using PcOptimizer.Core.Hardware;

namespace PcOptimizer.Core.Ai;

/// Instruções de sistema do assistente, com os dados reais coletados neste computador.
public static class AssistantPrompt
{
    public static ChatMessage System(HardwareSnapshot? hardware)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Você é o assistente do Ultimate PC Optimizer AI. Responda em português do Brasil, de forma técnica e objetiva.");
        sb.AppendLine("Regras: nunca invente dados de hardware nem resultados de FPS. Se um dado não estiver abaixo, diga que não sabe.");
        sb.AppendLine("Para qualquer alteração no sistema, explique riscos e peça confirmação. Nunca sugira desativar Windows Defender, firewall, Windows Update ou serviços essenciais.");

        if (hardware is not null)
        {
            sb.AppendLine();
            sb.AppendLine("Dados coletados neste computador:");
            sb.Append(hardware.ToDisplayText());
        }

        return new ChatMessage("system", sb.ToString());
    }
}
