using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace PreciseOptimizer;

internal static class TweakEngine
{
    private static readonly string AppDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PreciseOptimizer");

    private static readonly string SettingsPath = Path.Combine(AppDir, "settings.json");
    private static readonly string BackupPath = Path.Combine(AppDir, "backup.json");

    public static bool IsAdmin()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    public static IReadOnlyList<TweakDefinition> Catalog { get; } = BuildCatalog();

    private static List<TweakDefinition> BuildCatalog() =>
    [
        new()
        {
            Id = "power_plan",
            Label = "High Performance Power",
            Description = "Uses max CPU power instead of balanced saving.",
            Category = "Performance",
            DefaultOn = true,
            Apply = SetHighPerformancePower,
        },
        new()
        {
            Id = "game_mode",
            Label = "Game Mode",
            Description = "Windows prioritizes your game process.",
            Category = "Gaming",
            DefaultOn = true,
            Apply = EnableGameMode,
        },
        new()
        {
            Id = "game_dvr",
            Label = "Disable Game DVR",
            Description = "Stops background Xbox recording — big FPS helper.",
            Category = "Gaming",
            DefaultOn = true,
            Apply = DisableGameDvr,
        },
        new()
        {
            Id = "game_bar",
            Label = "Disable Xbox Game Bar",
            Description = "Reduces overlay overhead while gaming.",
            Category = "Gaming",
            Apply = DisableGameBar,
        },
        new()
        {
            Id = "visual_perf",
            Label = "Visual Best Performance",
            Description = "Turns down Windows animations and effects.",
            Category = "Performance",
            DefaultOn = true,
            Apply = SetVisualBestPerformance,
        },
        new()
        {
            Id = "transparency",
            Label = "Disable Transparency",
            Description = "Removes acrylic/blur on menus and taskbar.",
            Category = "Performance",
            Apply = DisableTransparency,
        },
        new()
        {
            Id = "mouse_accel",
            Label = "Disable Mouse Acceleration",
            Description = "Raw 1:1 mouse feel — helps FPS aim consistency.",
            Category = "Gaming",
            Apply = DisableMouseAcceleration,
        },
        new()
        {
            Id = "hags",
            Label = "GPU Hardware Scheduling",
            Description = "HAGS — can help on newer GPUs. Reboot after.",
            Category = "Advanced",
            RequiresAdmin = true,
            Apply = EnableHags,
        },
        new()
        {
            Id = "fso",
            Label = "Fullscreen Optimizations Tweak",
            Description = "Can reduce stutter — also set per game EXE.",
            Category = "Gaming",
            Apply = DisableFullscreenOptGlobal,
        },
        new()
        {
            Id = "temp_clean",
            Label = "Clear Temp Files",
            Description = "Deletes safe temp/cache folders.",
            Category = "Cleanup",
            DefaultOn = true,
            Apply = ClearTempFiles,
        },
        new()
        {
            Id = "standby_ram",
            Label = "Clear Standby RAM",
            Description = "Frees cached memory before you launch a game.",
            Category = "Cleanup",
            RequiresAdmin = true,
            DefaultOn = true,
            Apply = ClearStandbyRam,
        },
        new()
        {
            Id = "background_apps",
            Label = "Limit Background Apps",
            Description = "Stops UWP apps running in the background.",
            Category = "Performance",
            Apply = LimitBackgroundApps,
        },
        new()
        {
            Id = "disable_tips",
            Label = "Disable Windows Tips",
            Description = "Less popups and background suggestion services.",
            Category = "Performance",
            Apply = DisableTips,
        },
        new()
        {
            Id = "cpu_responsiveness",
            Label = "CPU System Responsiveness",
            Description = "MMCSS tweak — gives games more CPU time vs background.",
            Category = "CPU",
            RequiresAdmin = true,
            DefaultOn = true,
            Apply = SetCpuSystemResponsiveness,
        },
        new()
        {
            Id = "cpu_priority",
            Label = "CPU Gaming Priority",
            Description = "Win32PrioritySeparation — shorter CPU quanta for games.",
            Category = "CPU",
            RequiresAdmin = true,
            DefaultOn = true,
            Apply = SetCpuPrioritySeparation,
        },
        new()
        {
            Id = "cpu_core_parking",
            Label = "Disable CPU Core Parking",
            Description = "Keeps all CPU cores awake under load (powercfg).",
            Category = "CPU",
            RequiresAdmin = true,
            Apply = DisableCpuCoreParking,
        },
        new()
        {
            Id = "menu_speed",
            Label = "Faster Menu Animations",
            Description = "MenuShowDelay = 0 — snappier right-click menus.",
            Category = "CPU",
            Apply = SetFastMenus,
        },
        new()
        {
            Id = "gpu_mpo",
            Label = "Disable Multiplane Overlay",
            Description = "Fixes stutter on some GPUs — reboot after.",
            Category = "GPU",
            RequiresAdmin = true,
            Apply = DisableMpo,
        },
        new()
        {
            Id = "gpu_tdr",
            Label = "GPU TDR Delay",
            Description = "Reduces GPU timeout crashes under heavy load.",
            Category = "GPU",
            RequiresAdmin = true,
            Apply = SetGpuTdrDelay,
        },
        new()
        {
            Id = "gpu_prefer_max",
            Label = "Prefer Max GPU Performance",
            Description = "Global DirectX GPU preference for performance.",
            Category = "GPU",
            Apply = PreferMaxGpuPerformance,
        },
        new()
        {
            Id = "net_throttle",
            Label = "Disable Network Throttling",
            Description = "Removes Windows multimedia network throttling.",
            Category = "Network",
            RequiresAdmin = true,
            DefaultOn = true,
            Apply = DisableNetworkThrottling,
        },
        new()
        {
            Id = "net_nodelay",
            Label = "TCP No Delay (Gaming)",
            Description = "Lower latency TCP acks — helps online games.",
            Category = "Network",
            RequiresAdmin = true,
            Apply = SetTcpNoDelay,
        },
        new()
        {
            Id = "disable_hibernate",
            Label = "Disable Hibernation",
            Description = "Frees disk space — removes hiberfil.sys.",
            Category = "Cleanup",
            RequiresAdmin = true,
            Apply = DisableHibernation,
        },
        new()
        {
            Id = "disable_sysmain",
            Label = "Disable SysMain (Superfetch)",
            Description = "Stops background disk prefetch on SSD systems.",
            Category = "Advanced",
            RequiresAdmin = true,
            Apply = DisableSysMain,
        },
        new()
        {
            Id = "disable_telemetry_tasks",
            Label = "Reduce Telemetry Tasks",
            Description = "Disables common CompatTel scheduled tasks.",
            Category = "Advanced",
            RequiresAdmin = true,
            Apply = DisableTelemetryTasks,
        },
        new()
        {
            Id = "mmcss_games",
            Label = "MMCSS Game Priority",
            Description = "High scheduling priority for the Games multimedia class.",
            Category = "Gaming",
            RequiresAdmin = true,
            DefaultOn = true,
            Apply = SetMmcssGamesPriority,
        },
        new()
        {
            Id = "usb_selective_suspend",
            Label = "Disable USB Selective Suspend",
            Description = "Keeps USB devices awake — lowers mouse/keyboard input lag.",
            Category = "Gaming",
            RequiresAdmin = true,
            Apply = DisableUsbSelectiveSuspend,
        },
        new()
        {
            Id = "disable_power_throttling",
            Label = "Disable Power Throttling",
            Description = "Stops Windows from throttling foreground apps under load.",
            Category = "Performance",
            RequiresAdmin = true,
            Apply = DisablePowerThrottling,
        },
        new()
        {
            Id = "disable_ndu",
            Label = "Disable NDU (Network Usage)",
            Description = "Turns off network data usage monitoring — can reduce latency spikes.",
            Category = "Network",
            RequiresAdmin = true,
            Apply = DisableNdu,
        },
        new()
        {
            Id = "tcp_delack",
            Label = "TCP DelAck = 0",
            Description = "Sends TCP acks immediately — pairs with TCP No Delay for online games.",
            Category = "Network",
            RequiresAdmin = true,
            Apply = SetTcpDelAckZero,
        },
        new()
        {
            Id = "disable_pointer_trails",
            Label = "Disable Pointer Trails",
            Description = "Removes mouse trail effects for cleaner aim visuals.",
            Category = "Gaming",
            Apply = DisablePointerTrails,
        },
    ];

    public static Dictionary<string, bool> LoadToggleState()
    {
        Directory.CreateDirectory(AppDir);
        var map = Catalog.ToDictionary(t => t.Id, t => t.DefaultOn);
        if (!File.Exists(SettingsPath)) return map;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            if (doc.RootElement.TryGetProperty("toggles", out var toggles))
            {
                foreach (var prop in toggles.EnumerateObject())
                {
                    if (map.ContainsKey(prop.Name))
                        map[prop.Name] = prop.Value.GetBoolean();
                }
            }
        }
        catch { /* ignore */ }
        return map;
    }

    public static void SaveToggleState(Dictionary<string, bool> state)
    {
        Directory.CreateDirectory(AppDir);
        var json = JsonSerializer.Serialize(new { toggles = state }, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsPath, json);
    }

    public static SystemInfo GetSystemInfo()
    {
        var info = new SystemInfo { IsAdmin = IsAdmin() };

        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher("SELECT Caption, TotalVisibleMemorySize FROM Win32_OperatingSystem");
            foreach (System.Management.ManagementObject obj in searcher.Get())
            {
                info.OsName = obj["Caption"]?.ToString()?.Trim() ?? info.OsName;
                if (obj["TotalVisibleMemorySize"] is ulong kb64)
                    info.RamGb = Math.Round(kb64 / 1024.0 / 1024.0, 1);
                else if (obj["TotalVisibleMemorySize"] is uint kb)
                    info.RamGb = Math.Round(kb / 1024.0 / 1024.0, 1);
                else if (obj["TotalVisibleMemorySize"] != null && ulong.TryParse(obj["TotalVisibleMemorySize"].ToString(), out var parsed))
                    info.RamGb = Math.Round(parsed / 1024.0 / 1024.0, 1);
            }
        }
        catch { /* WMI optional */ }

        try
        {
            using var cpuSearch = new System.Management.ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
            foreach (System.Management.ManagementObject obj in cpuSearch.Get())
            {
                info.Cpu = obj["Name"]?.ToString()?.Trim() ?? info.Cpu;
                break;
            }
        }
        catch { }

        try
        {
            using var gpuSearch = new System.Management.ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
            foreach (System.Management.ManagementObject obj in gpuSearch.Get())
            {
                info.Gpu = obj["Name"]?.ToString()?.Trim() ?? info.Gpu;
                break;
            }
        }
        catch { }

        var (code, output) = RunCmd("powercfg", "/GETACTIVESCHEME");
        if (code == 0)
        {
            var line = output.Split('\n').FirstOrDefault(l => l.Contains('('));
            if (line != null) info.PowerPlan = line.Trim();
        }

        var gm = ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled");
        info.GameMode = gm == 1 ? true : gm == 0 ? false : null;

        var dvr = ReadRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled")
                  ?? ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled");
        info.GameDvr = dvr == 1 ? true : dvr == 0 ? false : null;

        var hags = ReadRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
        info.Hags = hags == 2 ? true : hags == 1 ? false : null;

        return info;
    }

    public static List<TweakResult> ApplySelected(IEnumerable<string> ids, Action<string>? log = null)
    {
        var results = new List<TweakResult>();
        var set = ids.ToHashSet();
        foreach (var tweak in Catalog.Where(t => set.Contains(t.Id)))
        {
            log?.Invoke($"Applying: {tweak.Label}...");
            TweakResult result;
            if (tweak.RequiresAdmin && !IsAdmin())
                result = new TweakResult(tweak.Label, false, "Run Visual Studio / EXE as Administrator.");
            else
            {
                try { result = tweak.Apply(); }
                catch (Exception ex) { result = new TweakResult(tweak.Label, false, ex.Message); }
            }
            results.Add(result);
            log?.Invoke($"  {(result.Ok ? "OK" : "SKIP")} — {result.Message}");
        }
        return results;
    }

    public static TweakResult RestoreBackup(Action<string>? log = null)
    {
        if (!File.Exists(BackupPath))
            return new TweakResult("Restore", false, "No backup found.");

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(BackupPath));
            var root = doc.RootElement;
            RestoreKey(root, "game_mode", Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", log);
            RestoreKey(root, "game_dvr_store", Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", log);
            RestoreKey(root, "game_dvr_app", Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", log);
            RestoreKey(root, "transparency", Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", log);
            if (IsAdmin())
            {
                RestoreKey(root, "hags", Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", log);
                RestoreKey(root, "cpu_responsiveness", Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", log);
                RestoreKey(root, "cpu_priority", Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", log);
                RestoreKey(root, "gpu_mpo", Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", log);
                RestoreKey(root, "gpu_tdr", Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "TdrDelay", log);
                RestoreKey(root, "net_throttle", Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", log);
                RestoreKey(root, "net_nodelay", Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "TcpAckFrequency", log);
                RestoreKey(root, "tcp_delack", Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "TcpDelAckTicks", log);
                RestoreKey(root, "disable_ndu", Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Ndu\Parameters", "EnableNdu", log);
                RestoreKey(root, "disable_power_throttling", Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", log);
                RestoreKey(root, "mmcss_gpu", Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", log);
                RestoreKey(root, "mmcss_pri", Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", log);
            }
            RestoreKey(root, "menu_speed", Registry.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", log, RegistryValueKind.String);
            RestoreKey(root, "pointer_trails", Registry.CurrentUser, @"Control Panel\Mouse", "MouseTrails", log, RegistryValueKind.String);
            return new TweakResult("Restore", true, "Backup restored where possible.");
        }
        catch (Exception ex)
        {
            return new TweakResult("Restore", false, ex.Message);
        }
    }

    // ─── registry helpers ───────────────────────────────────────────────────

    private static void EnsureDir() => Directory.CreateDirectory(AppDir);

    private static void SaveBackup(string key, int? value)
    {
        EnsureDir();
        Dictionary<string, int?> data;
        if (File.Exists(BackupPath))
        {
            try { data = JsonSerializer.Deserialize<Dictionary<string, int?>>(File.ReadAllText(BackupPath)) ?? new(); }
            catch { data = new(); }
        }
        else data = new();

        if (!data.ContainsKey(key))
        {
            data[key] = value;
            File.WriteAllText(BackupPath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private static void RestoreKey(JsonElement root, string key, RegistryKey hive, string path, string name, Action<string>? log, RegistryValueKind kind = RegistryValueKind.DWord)
    {
        if (!root.TryGetProperty(key, out var el) || el.ValueKind == JsonValueKind.Null) return;
        if (kind == RegistryValueKind.String)
        {
            using var regKey = hive.CreateSubKey(path, true);
            regKey?.SetValue(name, el.GetInt32().ToString(), RegistryValueKind.String);
        }
        else
        {
            WriteRegDword(hive, path, name, el.GetInt32());
        }
        log?.Invoke($"Restored {name}.");
    }

    private static int? ReadRegDword(RegistryKey hive, string path, string name)
    {
        try
        {
            using var key = hive.OpenSubKey(path, false);
            if (key?.GetValue(name) is int i) return i;
            if (key?.GetValue(name) is byte[] bytes && bytes.Length >= 4) return BitConverter.ToInt32(bytes, 0);
        }
        catch { }
        return null;
    }

    private static void WriteRegDword(RegistryKey hive, string path, string name, int value)
    {
        using var key = hive.CreateSubKey(path, true);
        key?.SetValue(name, value, RegistryValueKind.DWord);
    }

    private static (int code, string output) RunCmd(string file, string args, int timeoutMs = 30000)
    {
        try
        {
            using var p = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = file,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                },
            };
            p.Start();
            var stdout = p.StandardOutput.ReadToEnd();
            var stderr = p.StandardError.ReadToEnd();
            p.WaitForExit(timeoutMs);
            return (p.ExitCode, (stdout + stderr).Trim());
        }
        catch (Exception ex)
        {
            return (1, ex.Message);
        }
    }

    private static (int code, string output) RunPs(string script, int timeoutMs = 60000)
    {
        var encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
        return RunCmd("powershell", $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encoded}", timeoutMs);
    }

    // ─── tweaks ─────────────────────────────────────────────────────────────

    private static TweakResult SetHighPerformancePower()
    {
        foreach (var guid in new[] { "e9a42b02-d5df-448d-aa00-03f14749eb61", "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" })
        {
            var (code, _) = RunCmd("powercfg", $"/SETACTIVE {guid}");
            if (code == 0) return new("High Performance Power", true, "Power plan set to high performance.");
        }
        return new("High Performance Power", false, "Could not change power plan.");
    }

    private static TweakResult EnableGameMode()
    {
        SaveBackup("game_mode", ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled"));
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1);
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1);
        return new("Game Mode", true, "Game Mode enabled.");
    }

    private static TweakResult DisableGameDvr()
    {
        SaveBackup("game_dvr_store", ReadRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled"));
        SaveBackup("game_dvr_app", ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled"));
        WriteRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0);
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0);
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "GameDVR_Enabled", 0);
        return new("Disable Game DVR", true, "Background capture disabled.");
    }

    private static TweakResult DisableGameBar()
    {
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 0);
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "ShowStartupPanel", 0);
        return new("Disable Xbox Game Bar", true, "Game Bar overlay reduced.");
    }

    private static TweakResult SetVisualBestPerformance()
    {
        var ps = @"
$p='HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects'
if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null }
Set-ItemProperty -Path $p -Name VisualFXSetting -Value 2
Write-Output ok";
        var (code, out_) = RunPs(ps);
        return code == 0 && out_.Contains("ok", StringComparison.OrdinalIgnoreCase)
            ? new("Visual Best Performance", true, "Windows animations reduced.")
            : new("Visual Best Performance", false, out_);
    }

    private static TweakResult DisableTransparency()
    {
        SaveBackup("transparency", ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency"));
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0);
        return new("Disable Transparency", true, "Transparency effects off.");
    }

    private static TweakResult DisableMouseAcceleration()
    {
        var ps = @"
$p='HKCU:\Control Panel\Mouse'
Set-ItemProperty -Path $p -Name MouseSpeed -Value '0'
Set-ItemProperty -Path $p -Name MouseThreshold1 -Value '0'
Set-ItemProperty -Path $p -Name MouseThreshold2 -Value '0'
Write-Output ok";
        var (code, out_) = RunPs(ps);
        return code == 0 && out_.Contains("ok", StringComparison.OrdinalIgnoreCase)
            ? new("Disable Mouse Acceleration", true, "Enhance pointer precision off.")
            : new("Disable Mouse Acceleration", false, out_);
    }

    private static TweakResult EnableHags()
    {
        SaveBackup("hags", ReadRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode"));
        WriteRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2);
        return new("GPU Hardware Scheduling", true, "HAGS enabled — reboot required.");
    }

    private static TweakResult DisableFullscreenOptGlobal()
    {
        SaveBackup("fse", ReadRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode"));
        WriteRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2);
        return new("Fullscreen Optimizations Tweak", true, "Global FSO tweak applied.");
    }

    private static TweakResult ClearTempFiles()
    {
        long freed = 0;
        var count = 0;
        foreach (var dir in new[] { Path.GetTempPath(), @"C:\Windows\Temp" }.Distinct())
        {
            if (!Directory.Exists(dir)) continue;
            try
            {
                foreach (var file in Directory.EnumerateFiles(dir))
                {
                    try { var len = new FileInfo(file).Length; File.Delete(file); freed += len; count++; }
                    catch { }
                }
                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    try
                    {
                        foreach (var f in Directory.EnumerateFiles(sub, "*", SearchOption.AllDirectories))
                        {
                            try { freed += new FileInfo(f).Length; } catch { }
                        }
                        Directory.Delete(sub, true);
                        count++;
                    }
                    catch { }
                }
            }
            catch { }
        }
        var mb = Math.Round(freed / 1024.0 / 1024.0, 1);
        return new("Clear Temp Files", true, $"Removed {count} items (~{mb} MB).");
    }

    private static TweakResult ClearStandbyRam()
    {
        var ps = @"
[System.GC]::Collect()
[System.GC]::WaitForPendingFinalizers()
rundll32.exe advapi32.dll,ProcessIdleTasks 2>$null
Start-Sleep -Milliseconds 600
$os=Get-CimInstance Win32_OperatingSystem
Write-Output (""free_mb="" + [math]::Round($os.FreePhysicalMemory/1024,1))";
        var (code, out_) = RunPs(ps);
        return code == 0 ? new("Clear Standby RAM", true, out_) : new("Clear Standby RAM", false, out_);
    }

    private static TweakResult LimitBackgroundApps()
    {
        SaveBackup("background", ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled"));
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1);
        return new("Limit Background Apps", true, "Background apps limited.");
    }

    private static TweakResult DisableTips()
    {
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0);
        WriteRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", 0);
        return new("Disable Windows Tips", true, "Tips and suggestions reduced.");
    }

    private static TweakResult SetCpuSystemResponsiveness()
    {
        const string path = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        SaveBackup("cpu_responsiveness", ReadRegDword(Registry.LocalMachine, path, "SystemResponsiveness"));
        WriteRegDword(Registry.LocalMachine, path, "SystemResponsiveness", 0);
        return new("CPU System Responsiveness", true, "SystemResponsiveness set to 0.");
    }

    private static TweakResult SetCpuPrioritySeparation()
    {
        const string path = @"SYSTEM\CurrentControlSet\Control\PriorityControl";
        SaveBackup("cpu_priority", ReadRegDword(Registry.LocalMachine, path, "Win32PrioritySeparation"));
        WriteRegDword(Registry.LocalMachine, path, "Win32PrioritySeparation", 38);
        return new("CPU Gaming Priority", true, "Win32PrioritySeparation set for gaming.");
    }

    private static TweakResult DisableCpuCoreParking()
    {
        var ps = @"
$scheme = (powercfg /GETACTIVESCHEME) -replace '.*: ',''
powercfg -setacvalueindex $scheme SUB_PROCESSOR CPMINCORES 100
powercfg -setdcvalueindex $scheme SUB_PROCESSOR CPMINCORES 100
powercfg -setactive $scheme
Write-Output ok";
        var (code, out_) = RunPs(ps);
        return code == 0 && out_.Contains("ok", StringComparison.OrdinalIgnoreCase)
            ? new("Disable CPU Core Parking", true, "Minimum processor cores set to 100%.")
            : new("Disable CPU Core Parking", false, out_);
    }

    private static TweakResult SetFastMenus()
    {
        SaveBackup("menu_speed", ReadRegStringAsInt(Registry.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay"));
        using (var key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop", true))
            key?.SetValue("MenuShowDelay", "0", RegistryValueKind.String);
        return new("Faster Menu Animations", true, "MenuShowDelay set to 0.");
    }

    private static TweakResult DisableMpo()
    {
        const string path = @"SOFTWARE\Microsoft\Windows\Dwm";
        SaveBackup("gpu_mpo", ReadRegDword(Registry.LocalMachine, path, "OverlayTestMode"));
        WriteRegDword(Registry.LocalMachine, path, "OverlayTestMode", 5);
        return new("Disable Multiplane Overlay", true, "MPO disabled — reboot required.");
    }

    private static TweakResult SetGpuTdrDelay()
    {
        const string path = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
        SaveBackup("gpu_tdr", ReadRegDword(Registry.LocalMachine, path, "TdrDelay"));
        WriteRegDword(Registry.LocalMachine, path, "TdrDelay", 10);
        return new("GPU TDR Delay", true, "TdrDelay increased to 10 seconds.");
    }

    private static TweakResult PreferMaxGpuPerformance()
    {
        const string path = @"Software\Microsoft\DirectX\UserGpuPreferences";
        SaveBackup("gpu_prefer_max", null); // string value — backup skipped if missing
        using (var key = Registry.CurrentUser.CreateSubKey(path, true))
            key?.SetValue("DirectXUserGlobalSettings", "SwapEffectUpgradeEnable=1;", RegistryValueKind.String);
        return new("Prefer Max GPU Performance", true, "DirectX global GPU preference updated.");
    }

    private static TweakResult DisableNetworkThrottling()
    {
        const string path = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        SaveBackup("net_throttle", ReadRegDword(Registry.LocalMachine, path, "NetworkThrottlingIndex"));
        WriteRegDword(Registry.LocalMachine, path, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF));
        return new("Disable Network Throttling", true, "NetworkThrottlingIndex disabled.");
    }

    private static TweakResult SetTcpNoDelay()
    {
        const string path = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
        SaveBackup("net_nodelay", ReadRegDword(Registry.LocalMachine, path, "TcpAckFrequency"));
        WriteRegDword(Registry.LocalMachine, path, "TcpAckFrequency", 1);
        WriteRegDword(Registry.LocalMachine, path, "TCPNoDelay", 1);
        return new("TCP No Delay (Gaming)", true, "TcpAckFrequency and TCPNoDelay set.");
    }

    private static TweakResult DisableHibernation()
    {
        var (code, out_) = RunCmd("powercfg", "/hibernate off");
        return code == 0
            ? new("Disable Hibernation", true, "Hibernation disabled — hiberfil.sys removed.")
            : new("Disable Hibernation", false, out_);
    }

    private static TweakResult DisableSysMain()
    {
        var (code, out_) = RunCmd("sc", "config SysMain start= disabled");
        if (code != 0)
            return new("Disable SysMain (Superfetch)", false, out_);
        RunCmd("sc", "stop SysMain");
        return new("Disable SysMain (Superfetch)", true, "SysMain service disabled.");
    }

    private static TweakResult DisableTelemetryTasks()
    {
        var ps = @"
$tasks = @(
  '\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser',
  '\Microsoft\Windows\Application Experience\ProgramDataUpdater',
  '\Microsoft\Windows\Autochk\Proxy'
)
$ok = 0
foreach ($t in $tasks) {
  try { Disable-ScheduledTask -TaskName $t -ErrorAction Stop; $ok++ } catch {}
}
Write-Output ""disabled=$ok""";
        var (code, out_) = RunPs(ps);
        return code == 0
            ? new("Reduce Telemetry Tasks", true, out_)
            : new("Reduce Telemetry Tasks", false, out_);
    }

    private static TweakResult SetMmcssGamesPriority()
    {
        const string path = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games";
        SaveBackup("mmcss_gpu", ReadRegDword(Registry.LocalMachine, path, "GPU Priority"));
        SaveBackup("mmcss_pri", ReadRegDword(Registry.LocalMachine, path, "Priority"));
        using (var key = Registry.LocalMachine.CreateSubKey(path, true))
        {
            key?.SetValue("GPU Priority", 8, RegistryValueKind.DWord);
            key?.SetValue("Priority", 6, RegistryValueKind.DWord);
            key?.SetValue("Scheduling Category", "High", RegistryValueKind.String);
            key?.SetValue("SFIO Priority", "High", RegistryValueKind.String);
        }
        return new("MMCSS Game Priority", true, "Games multimedia class set to high priority.");
    }

    private static TweakResult DisableUsbSelectiveSuspend()
    {
        var ps = @"
$scheme = (powercfg /GETACTIVESCHEME) -replace '.*: ',''
$usb = '2a737441-1930-4402-8d77-b2bebba308a3'
$setting = '48e6b7a6-50f5-4782-a5d4-53bb8fbc07df'
powercfg -setacvalueindex $scheme $usb $setting 0
powercfg -setdcvalueindex $scheme $usb $setting 0
powercfg -setactive $scheme
Write-Output ok";
        var (code, out_) = RunPs(ps);
        return code == 0 && out_.Contains("ok", StringComparison.OrdinalIgnoreCase)
            ? new("Disable USB Selective Suspend", true, "USB selective suspend disabled.")
            : new("Disable USB Selective Suspend", false, out_);
    }

    private static TweakResult DisablePowerThrottling()
    {
        const string path = @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling";
        SaveBackup("disable_power_throttling", ReadRegDword(Registry.LocalMachine, path, "PowerThrottlingOff"));
        WriteRegDword(Registry.LocalMachine, path, "PowerThrottlingOff", 1);
        return new("Disable Power Throttling", true, "Power throttling disabled for foreground apps.");
    }

    private static TweakResult DisableNdu()
    {
        const string path = @"SYSTEM\CurrentControlSet\Services\Ndu\Parameters";
        SaveBackup("disable_ndu", ReadRegDword(Registry.LocalMachine, path, "EnableNdu"));
        WriteRegDword(Registry.LocalMachine, path, "EnableNdu", 0);
        return new("Disable NDU (Network Usage)", true, "Network data usage service disabled — reboot recommended.");
    }

    private static TweakResult SetTcpDelAckZero()
    {
        const string path = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
        SaveBackup("tcp_delack", ReadRegDword(Registry.LocalMachine, path, "TcpDelAckTicks"));
        WriteRegDword(Registry.LocalMachine, path, "TcpDelAckTicks", 0);
        return new("TCP DelAck = 0", true, "TcpDelAckTicks set to 0.");
    }

    private static TweakResult DisablePointerTrails()
    {
        SaveBackup("pointer_trails", ReadRegStringAsInt(Registry.CurrentUser, @"Control Panel\Mouse", "MouseTrails"));
        using (var key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Mouse", true))
            key?.SetValue("MouseTrails", "0", RegistryValueKind.String);
        return new("Disable Pointer Trails", true, "Mouse pointer trails disabled.");
    }

    private static int? ReadRegStringAsInt(RegistryKey hive, string path, string name)
    {
        try
        {
            using var key = hive.OpenSubKey(path, false);
            if (key?.GetValue(name) is string s && int.TryParse(s, out var i)) return i;
        }
        catch { }
        return null;
    }
}
