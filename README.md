# Precise Optimizer (Visual Studio 2022)

C# WinForms app — gaming tweaks, game presets, system monitor. Build in VS or ship an installer for users.

## Open in Visual Studio 2022

1. Open **`PreciseOptimizer.sln`**
2. Wait for NuGet restore
3. Press **F5** to build and run

## Build the installer (Setup.exe)

Users get: **desktop shortcut**, **Start Menu entry**, **Uninstall in Windows Settings**, and **in-app auto-updates**.

### One-time: install Inno Setup 6

Download: https://jrsoftware.org/isdl.php

### Build

From PowerShell in this folder:

```powershell
.\publish.ps1
```

Output:

| File | Purpose |
|------|---------|
| `dist\PreciseOptimizer-Setup.exe` | Give this to users |
| `publish\win-x64\` | Raw app folder (testing) |

The installer is **self-contained** — users do **not** need .NET installed separately.

### Ship an update

1. Bump version in `PreciseOptimizer\PreciseOptimizer.csproj` (`<Version>1.0.1</Version>`)
2. Run `.\publish.ps1`
3. Create a GitHub Release and upload **`PreciseOptimizer-Setup.exe`**
   - Tag format for CI: `optimizer-v1.0.1`
   - Asset name must be exactly **`PreciseOptimizer-Setup.exe`** (auto-update looks for this)

Installed apps check GitHub Releases on startup and offer to download + silently install updates.

Optional: host `update.json` on your site and set `ManifestUrl` in `UpdateSettings.cs`.

## Requirements (developers)

- Visual Studio 2022 + **.NET desktop development**
- **.NET 8 SDK**
- **Inno Setup 6** (installer only)

## Run as Administrator

Some tweaks need admin. Run the installed app or Visual Studio as administrator, or approve the UAC prompt when applying tweaks.

## Settings location

`%APPDATA%\PreciseOptimizer\` (kept on uninstall)

## CLI

```bat
PreciseOptimizer.exe --no-update
```

Skips the startup update check.
