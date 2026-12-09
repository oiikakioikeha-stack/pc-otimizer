using System.Text;

namespace PcOptimizer.Core.Hardware;

public sealed record GpuInfo(string Name, string Vendor, long? VramBytes);
public sealed record PhysicalDiskInfo(string Name, string MediaType, long SizeBytes);
public sealed record VolumeInfo(string Name, long TotalBytes, long FreeBytes);

/// Retrato do hardware e do sistema. Campos nulos significam "não foi possível ler".
public sealed class HardwareSnapshot
{
    public string? CpuName { get; init; }
    public int? CpuCores { get; init; }
    public int? CpuThreads { get; init; }
    public int? CpuMaxClockMhz { get; init; }
    public IReadOnlyList<GpuInfo> Gpus { get; init; } = [];
    public long? RamTotalBytes { get; init; }
    public int? RamSpeedMhz { get; init; }
    public int? RamModules { get; init; }
    public string? Motherboard { get; init; }
    public string? BiosVersion { get; init; }
    public IReadOnlyList<PhysicalDiskInfo> PhysicalDisks { get; init; } = [];
    public IReadOnlyList<VolumeInfo> Volumes { get; init; } = [];
    public string? WindowsVersion { get; init; }
    public DateTime CollectedAt { get; init; } = DateTime.Now;

    public string ToDisplayText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Processador: {CpuName ?? "não disponível"}");
        sb.AppendLine($"  Núcleos/threads: {Fmt(CpuCores)} / {Fmt(CpuThreads)}   Clock máx.: {Fmt(CpuMaxClockMhz)} MHz");

        if (Gpus.Count == 0)
            sb.AppendLine("GPU: não detectada");
        foreach (var g in Gpus)
        {
            var vram = g.VramBytes is long v ? Gb(v) : "não disponível";
            sb.AppendLine($"GPU: {g.Name} ({g.Vendor})  VRAM reportada: {vram}");
        }

        sb.AppendLine($"RAM: {(RamTotalBytes is long r ? Gb(r) : "não disponível")}   módulos: {Fmt(RamModules)}   velocidade: {Fmt(RamSpeedMhz)} MHz");
        sb.AppendLine($"Placa-mãe: {Motherboard ?? "não disponível"}");
        sb.AppendLine($"BIOS: {BiosVersion ?? "não disponível"}");
        foreach (var d in PhysicalDisks)
            sb.AppendLine($"Disco físico: {d.Name} [{d.MediaType}] {Gb(d.SizeBytes)}");
        foreach (var v in Volumes)
            sb.AppendLine($"Volume {v.Name}: {Gb(v.FreeBytes)} livres de {Gb(v.TotalBytes)}");
        sb.AppendLine($"Windows: {WindowsVersion ?? "não disponível"}");
        sb.AppendLine($"Coletado em: {CollectedAt:g}");
        sb.AppendLine("Obs.: VRAM vem do Win32_VideoController, que pode limitar o valor a 4 GB em placas maiores.");
        return sb.ToString();
    }

    private static string Fmt(int? value) => value?.ToString() ?? "n/d";
    private static string Gb(long bytes) => $"{bytes / 1024.0 / 1024 / 1024:0.0} GB";
}
