using System.Runtime.InteropServices;

namespace PcOptimizer.Core.Monitoring;

public sealed record LiveSample(double CpuPercent, double RamPercent, long RamUsedBytes, long RamTotalBytes);

/// Mede uso de CPU e RAM a partir das APIs do Windows. Os eventos chegam em thread de fundo.
public sealed class SystemMonitor : IDisposable
{
    private CancellationTokenSource? _cts;
    private ulong _prevIdle, _prevKernel, _prevUser;

    public event Action<LiveSample>? SampleReady;

    public void Start(TimeSpan interval)
    {
        Stop();
        _cts = new CancellationTokenSource();
        _ = RunAsync(interval, _cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    public void Dispose() => Stop();

    private async Task RunAsync(TimeSpan interval, CancellationToken ct)
    {
        ReadCpuTimes(out _prevIdle, out _prevKernel, out _prevUser);
        using var timer = new PeriodicTimer(interval);
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
                SampleReady?.Invoke(Sample());
        }
        catch (OperationCanceledException)
        {
            // Monitoramento parado normalmente.
        }
    }

    private LiveSample Sample()
    {
        ReadCpuTimes(out var idle, out var kernel, out var user);
        var idleDelta = idle - _prevIdle;
        var totalDelta = (kernel - _prevKernel) + (user - _prevUser); // "kernel" já inclui o tempo ocioso
        _prevIdle = idle;
        _prevKernel = kernel;
        _prevUser = user;
        var cpu = totalDelta == 0 ? 0.0 : Math.Clamp((1.0 - (double)idleDelta / totalDelta) * 100.0, 0, 100);

        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        GlobalMemoryStatusEx(ref mem);
        var total = (long)mem.ullTotalPhys;
        var used = total - (long)mem.ullAvailPhys;
        return new LiveSample(cpu, mem.dwMemoryLoad, used, total);
    }

    private static void ReadCpuTimes(out ulong idle, out ulong kernel, out ulong user)
    {
        GetSystemTimes(out var i, out var k, out var u);
        idle = i.Value;
        kernel = k.Value;
        user = u.Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
        public readonly ulong Value => ((ulong)dwHighDateTime << 32) | dwLowDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);
}
