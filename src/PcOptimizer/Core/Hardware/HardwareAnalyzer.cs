using System.Management;

namespace PcOptimizer.Core.Hardware;

/// Lê o hardware via WMI e APIs do Windows. Nada é inventado: o que não puder ser lido fica nulo.
public static class HardwareAnalyzer
{
    public static Task<HardwareSnapshot> AnalyzeAsync() => Task.Run(Analyze);

    private static HardwareSnapshot Analyze()
    {
        var cpu = QueryFirst("Win32_Processor");
        var board = QueryFirst("Win32_BaseBoard");
        var bios = QueryFirst("Win32_BIOS");
        var os = QueryFirst("Win32_OperatingSystem");

        var memModules = Query("Win32_PhysicalMemory").ToList();
        long ramTotal = 0;
        foreach (var m in memModules)
            ramTotal += ToLong(m["Capacity"]) ?? 0;
        int? speed = memModules
            .Select(m => ToInt(m["ConfiguredClockSpeed"]) ?? ToInt(m["Speed"]))
            .FirstOrDefault(s => s is > 0);

        var gpus = Query("Win32_VideoController")
            .Select(g =>
            {
                var name = g["Name"]?.ToString() ?? "Desconhecida";
                var vendorSource = g["AdapterCompatibility"]?.ToString() ?? name;
                return new GpuInfo(name, VendorOf(vendorSource), ToLong(g["AdapterRAM"]));
            })
            .ToList();

        return new HardwareSnapshot
        {
            CpuName = cpu?["Name"]?.ToString()?.Trim(),
            CpuCores = ToInt(cpu?["NumberOfCores"]),
            CpuThreads = ToInt(cpu?["NumberOfLogicalProcessors"]),
            CpuMaxClockMhz = ToInt(cpu?["MaxClockSpeed"]),
            Gpus = gpus,
            RamTotalBytes = memModules.Count > 0 ? ramTotal : null,
            RamSpeedMhz = speed,
            RamModules = memModules.Count > 0 ? memModules.Count : null,
            Motherboard = board is null ? null : $"{board["Manufacturer"]} {board["Product"]}".Trim(),
            BiosVersion = bios?["SMBIOSBIOSVersion"]?.ToString(),
            PhysicalDisks = QueryPhysicalDisks(),
            Volumes = QueryVolumes(),
            WindowsVersion = os is null ? null : $"{os["Caption"]} {os["Version"]}".Trim()
        };
    }

    private static IReadOnlyList<PhysicalDiskInfo> QueryPhysicalDisks()
    {
        var list = new List<PhysicalDiskInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"\\.\root\Microsoft\Windows\Storage",
                "SELECT FriendlyName, MediaType, Size FROM MSFT_PhysicalDisk");
            foreach (ManagementObject d in searcher.Get())
            {
                list.Add(new PhysicalDiskInfo(
                    d["FriendlyName"]?.ToString() ?? "Disco",
                    MediaTypeName(ToInt(d["MediaType"])),
                    ToLong(d["Size"]) ?? 0));
            }
        }
        catch (ManagementException)
        {
            // Namespace de armazenamento indisponível nesta máquina.
        }
        return list;
    }

    private static IReadOnlyList<VolumeInfo> QueryVolumes() =>
        DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d => new VolumeInfo(d.Name, d.TotalSize, d.AvailableFreeSpace))
            .ToList();

    private static string MediaTypeName(int? type) => type switch
    {
        3 => "HDD",
        4 => "SSD",
        5 => "SCM",
        _ => "Desconhecido"
    };

    private static string VendorOf(string source)
    {
        if (source.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)) return "NVIDIA";
        if (source.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
            source.Contains("Advanced Micro Devices", StringComparison.OrdinalIgnoreCase) ||
            source.Contains("ATI", StringComparison.OrdinalIgnoreCase)) return "AMD";
        if (source.Contains("Intel", StringComparison.OrdinalIgnoreCase)) return "Intel";
        return "Outro";
    }

    private static IEnumerable<ManagementObject> Query(string wmiClass)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher($"SELECT * FROM {wmiClass}");
            return searcher.Get().Cast<ManagementObject>().ToList();
        }
        catch (ManagementException)
        {
            return [];
        }
    }

    private static ManagementObject? QueryFirst(string wmiClass) => Query(wmiClass).FirstOrDefault();

    private static int? ToInt(object? value) => value switch
    {
        null => null,
        int i => i,
        uint u => (int)u,
        ushort us => us,
        long l => (int)l,
        ulong ul => (int)ul,
        string s when int.TryParse(s, out var parsed) => parsed,
        _ => null
    };

    private static long? ToLong(object? value) => value switch
    {
        null => null,
        long l => l,
        ulong ul => (long)ul,
        int i => i,
        uint u => u,
        string s when long.TryParse(s, out var parsed) => parsed,
        _ => null
    };
}
