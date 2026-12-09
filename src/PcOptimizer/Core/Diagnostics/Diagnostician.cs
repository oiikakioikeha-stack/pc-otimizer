using PcOptimizer.Core.Hardware;
using PcOptimizer.Core.Startup;

namespace PcOptimizer.Core.Diagnostics;

public enum Severity { Info, Warning, Critical }

/// Recomendação apenas informativa: o app nunca aplica nada automaticamente a partir daqui.
public sealed record Recommendation(Severity Severity, string Title, string Details);

public static class Diagnostician
{
    private const double GiB = 1024.0 * 1024 * 1024;

    public static string Label(Severity severity) => severity switch
    {
        Severity.Critical => "Crítico",
        Severity.Warning => "Atenção",
        _ => "Info"
    };

    /// Regras determinísticas sobre dados realmente coletados. Sem chute de FPS nem ganho prometido.
    public static IReadOnlyList<Recommendation> Analyze(
        HardwareSnapshot hw,
        IReadOnlyList<StartupEntry> startup,
        double? ramPercentNow)
    {
        var recs = new List<Recommendation>();

        if (hw.RamTotalBytes is long ramBytes)
        {
            var gb = ramBytes / GiB;
            if (gb < 8)
                recs.Add(new(Severity.Critical, "Memória RAM abaixo de 8 GB",
                    $"Detectados {gb:0.#} GB. Jogos e navegadores modernos tendem a sofrer com paginação nessa faixa. Ampliar a memória costuma ser a melhoria mais eficaz."));
            else if (gb < 16)
                recs.Add(new(Severity.Info, "16 GB é o recomendado para jogos atuais",
                    $"Detectados {gb:0.#} GB. Durante jogos mais exigentes, feche programas que não sejam necessários."));
        }

        if (hw.RamSpeedMhz is int speed && speed > 0 && speed <= 2400)
            recs.Add(new(Severity.Warning, "Memória operando em velocidade baixa",
                $"Velocidade reportada: {speed} MHz. Verifique na BIOS se o perfil XMP/EXPO está ativado. O app não altera a BIOS."));

        if (ramPercentNow is double pct && pct >= 90)
            recs.Add(new(Severity.Warning, "Uso de memória muito alto agora",
                $"{pct:0}% da RAM em uso. O Gerenciador de Tarefas do Windows mostra quais processos consomem mais memória."));

        if (hw.Gpus.Count == 0)
            recs.Add(new(Severity.Warning, "Nenhuma placa de vídeo detectada",
                "Não foi possível identificar adaptadores de vídeo. Verifique se os drivers estão instalados."));
        else if (hw.Gpus.All(g => g.Vendor == "Intel"))
            recs.Add(new(Severity.Info, "Apenas gráficos integrados detectados",
                "Jogos exigentes terão limitações. Reduzir resolução e qualidade gráfica costuma ser o ajuste mais útil."));

        if (hw.CpuThreads is int threads && threads <= 4)
            recs.Add(new(Severity.Warning, "Processador com poucos threads",
                $"{threads} threads detectados. Evite manter muitos programas pesados abertos ao mesmo tempo."));

        var enabledStartup = startup.Count(s => s.Enabled);
        if (enabledStartup > 10)
            recs.Add(new(Severity.Warning, "Muitos programas iniciam com o Windows",
                $"{enabledStartup} itens ativos na inicialização. Revise a aba Inicialização e desative o que não for necessário."));

        foreach (var volume in hw.Volumes)
        {
            if (volume.TotalBytes <= 0)
                continue;
            var freePct = 100.0 * volume.FreeBytes / volume.TotalBytes;
            if (freePct < 10)
                recs.Add(new(Severity.Warning, $"Pouco espaço livre em {volume.Name}",
                    $"Apenas {freePct:0}% livre. Pouco espaço prejudica atualizações e o arquivo de paginação."));
        }

        return recs;
    }

    /// Modelo sugerido para o assistente local, conforme a RAM detectada.
    public static string SuggestOllamaModel(long? ramTotalBytes)
    {
        var gb = (ramTotalBytes ?? 0) / GiB;
        return gb switch
        {
            < 8 => "qwen2.5-coder:1.5b",
            < 16 => "qwen2.5-coder:3b",
            _ => "qwen2.5-coder:7b"
        };
    }
}
