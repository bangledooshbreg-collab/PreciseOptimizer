using System.Diagnostics;
using System.Management;

namespace PreciseOptimizer;

internal sealed class SystemMonitor : IDisposable
{
    private PerformanceCounter? _cpuCounter;
    private PerformanceCounter? _ramCounter;
    private PerformanceCounter? _diskCounter;
    private PerformanceCounter? _netCounter;
    private readonly List<PerformanceCounter> _gpuCounters = new();
    private bool _gpuCountersReady;
    private int _warmupSamples;
    private long _totalRamBytes;
    private string _netInstance = "";

    public double CpuUsage { get; private set; }
    public double GpuUsage { get; private set; }
    public double RamUsagePercent { get; private set; }
    public double RamUsedGb { get; private set; }
    public double RamTotalGb { get; private set; }
    public double DiskUsagePercent { get; private set; }
    public double DiskUsedGb { get; private set; }
    public double DiskTotalGb { get; private set; }
    public double NetworkMbps { get; private set; }
    public int? CpuTempC { get; private set; }
    public int? GpuTempC { get; private set; }
    public bool GpuAvailable { get; private set; }

    public void Initialize()
    {
        InitCpuCounter();
        InitRamCounter();
        InitDiskCounter();
        InitNetworkCounter();
        InitGpuCounters();
        RefreshDiskSpace();
        PrimeCounters();
    }

    public void Sample()
    {
        if (_warmupSamples < 2)
        {
            PrimeCounters();
            _warmupSamples++;
            return;
        }

        CpuUsage = Smooth(CpuUsage, ReadCounter(_cpuCounter));
        GpuUsage = Smooth(GpuUsage, SampleGpuUsage());
        SampleRam();
        DiskUsagePercent = Smooth(DiskUsagePercent, ReadCounter(_diskCounter));
        SampleNetwork();
        CpuTempC = ReadCpuTemp();
        GpuTempC = ReadGpuTemp();
    }

    public List<ProcessRow> GetTopProcesses(int count = 8)
    {
        var list = new List<ProcessRow>();
        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(p.ProcessName)) continue;
                    var mem = p.WorkingSet64 / 1024.0 / 1024.0;
                    list.Add(new ProcessRow(p.ProcessName + ".exe", 0, mem));
                }
                catch { /* access denied */ }
                finally { p.Dispose(); }
            }
        }
        catch { /* ignore */ }

        return list.OrderByDescending(p => p.MemMb).Take(count).ToList();
    }

    private void InitCpuCounter()
    {
        // Matches Task Manager on Windows 10+ more closely than legacy Processor counter.
        if (TryCreateCounter("Processor Information", "% Processor Utility", "_Total", out _cpuCounter))
            return;
        TryCreateCounter("Processor", "% Processor Time", "_Total", out _cpuCounter);
    }

    private void InitRamCounter()
    {
        try
        {
            _ramCounter = new PerformanceCounter("Memory", "Available MBytes");
            _totalRamBytes = GetTotalRamBytes();
            RamTotalGb = _totalRamBytes / 1024.0 / 1024.0 / 1024.0;
        }
        catch { _ramCounter = null; }
    }

    private void InitDiskCounter()
    {
        TryCreateCounter("PhysicalDisk", "% Disk Time", "_Total", out _diskCounter);
    }

    private void InitNetworkCounter()
    {
        try
        {
            _netInstance = PickNetworkInstance();
            if (!string.IsNullOrEmpty(_netInstance))
                TryCreateCounter("Network Interface", "Bytes Total/sec", _netInstance, out _netCounter);
        }
        catch { _netCounter = null; }
    }

    private void InitGpuCounters()
    {
        _gpuCounters.ForEach(c => c.Dispose());
        _gpuCounters.Clear();
        _gpuCountersReady = false;

        try
        {
            if (!PerformanceCounterCategory.Exists("GPU Engine"))
                return;

            var cat = new PerformanceCounterCategory("GPU Engine");
            foreach (var instance in cat.GetInstanceNames())
            {
                if (!instance.Contains("phys_", StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    var counter = new PerformanceCounter("GPU Engine", "Utilization Percentage", instance);
                    counter.NextValue();
                    _gpuCounters.Add(counter);
                }
                catch { /* skip bad instance */ }
            }

            _gpuCountersReady = _gpuCounters.Count > 0;
        }
        catch { _gpuCountersReady = false; }

        GpuAvailable = _gpuCountersReady || CanQueryNvidiaSmi();
    }

    private static bool CanQueryNvidiaSmi()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "nvidia-smi",
                Arguments = "--query-gpu=utilization.gpu --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p == null) return false;
            p.WaitForExit(1500);
            return p.ExitCode == 0;
        }
        catch { return false; }
    }

    private static bool TryCreateCounter(string category, string counter, string instance, out PerformanceCounter? result)
    {
        result = null;
        try
        {
            result = new PerformanceCounter(category, counter, instance);
            result.NextValue();
            return true;
        }
        catch
        {
            result?.Dispose();
            result = null;
            return false;
        }
    }

    private void PrimeCounters()
    {
        ReadCounter(_cpuCounter);
        ReadCounter(_diskCounter);
        if (_netCounter != null) try { _netCounter.NextValue(); } catch { }
        foreach (var counter in _gpuCounters)
            ReadCounter(counter);
    }

    private double SampleGpuUsage()
    {
        var usage = 0.0;

        if (_gpuCountersReady)
        {
            foreach (var counter in _gpuCounters)
                usage = Math.Max(usage, ReadCounter(counter));
        }

        var nvidia = ReadNvidiaGpuUsage();
        if (nvidia.HasValue)
            usage = Math.Max(usage, nvidia.Value);

        return Math.Clamp(usage, 0, 100);
    }

    private static double? ReadNvidiaGpuUsage()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "nvidia-smi",
                Arguments = "--query-gpu=utilization.gpu --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p == null) return null;
            var output = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit(1500);
            if (double.TryParse(output.Split('\n').FirstOrDefault()?.Trim(), out var util))
                return Math.Clamp(util, 0, 100);
        }
        catch { }
        return null;
    }

    private static long GetTotalRamBytes()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                if (obj["TotalVisibleMemorySize"] is ulong kb) return (long)kb * 1024;
                if (obj["TotalVisibleMemorySize"] is uint kb32) return (long)kb32 * 1024;
                if (obj["TotalVisibleMemorySize"] != null && long.TryParse(obj["TotalVisibleMemorySize"].ToString(), out var parsed))
                    return parsed * 1024;
            }
        }
        catch { }
        return 16L * 1024 * 1024 * 1024;
    }

    private void SampleRam()
    {
        if (_ramCounter == null || _totalRamBytes <= 0) return;
        try
        {
            var availMb = _ramCounter.NextValue();
            var usedBytes = _totalRamBytes - (long)(availMb * 1024 * 1024);
            RamUsedGb = Math.Max(0, usedBytes / 1024.0 / 1024.0 / 1024.0);
            RamUsagePercent = Math.Clamp(usedBytes * 100.0 / _totalRamBytes, 0, 100);
        }
        catch { }
    }

    private void SampleNetwork()
    {
        if (_netCounter == null) return;
        try
        {
            var bytesPerSec = _netCounter.NextValue();
            NetworkMbps = bytesPerSec * 8 / 1_000_000.0;
        }
        catch { NetworkMbps = 0; }
    }

    private void RefreshDiskSpace()
    {
        try
        {
            var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase))
                        ?? DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady);
            if (drive == null) return;
            DiskTotalGb = drive.TotalSize / 1024.0 / 1024.0 / 1024.0;
            DiskUsedGb = (drive.TotalSize - drive.AvailableFreeSpace) / 1024.0 / 1024.0 / 1024.0;
            DiskUsagePercent = DiskTotalGb > 0 ? DiskUsedGb * 100.0 / DiskTotalGb : 0;
        }
        catch { }
    }

    private static double ReadCounter(PerformanceCounter? counter)
    {
        if (counter == null) return 0;
        try { return Math.Clamp(counter.NextValue(), 0, 100); }
        catch { return 0; }
    }

    private static double Smooth(double previous, double current) => previous * 0.35 + current * 0.65;

    private static string PickNetworkInstance()
    {
        try
        {
            var cat = new PerformanceCounterCategory("Network Interface");
            return cat.GetInstanceNames()
                .FirstOrDefault(n => !n.Contains("Loopback", StringComparison.OrdinalIgnoreCase)
                                     && !n.Contains("isatap", StringComparison.OrdinalIgnoreCase)
                                     && !n.Contains("Teredo", StringComparison.OrdinalIgnoreCase))
                   ?? "";
        }
        catch { return ""; }
    }

    private static int? ReadCpuTemp()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
            foreach (ManagementObject obj in searcher.Get())
            {
                if (obj["CurrentTemperature"] is uint raw)
                    return (int)Math.Round(raw / 10.0 - 273.15);
            }
        }
        catch { }
        return null;
    }

    private static int? ReadGpuTemp()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "nvidia-smi",
                Arguments = "--query-gpu=temperature.gpu --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p == null) return null;
            var output = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit(2000);
            if (int.TryParse(output.Split('\n').FirstOrDefault()?.Trim(), out var temp))
                return temp;
        }
        catch { }
        return null;
    }

    public void Dispose()
    {
        _cpuCounter?.Dispose();
        _ramCounter?.Dispose();
        _diskCounter?.Dispose();
        _netCounter?.Dispose();
        foreach (var counter in _gpuCounters)
            counter.Dispose();
        _gpuCounters.Clear();
    }
}

internal readonly record struct ProcessRow(string Name, double CpuPercent, double MemMb);
