; Precise Optimizer — Windows installer (Inno Setup 6)
; Build via ..\publish.ps1

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

#ifndef PublishDir
  #define PublishDir "..\publish\win-x64"
#endif

[Setup]
AppId={{B4E8F2A1-9C3D-4F5E-A6B7-1D2E3F4A5B6C}
AppName=Precise Optimizer
AppVersion={#MyAppVersion}
AppVerName=Precise Optimizer {#MyAppVersion}
AppPublisher=Precise
DefaultDirName={autopf}\Precise Optimizer
DefaultGroupName=Precise Optimizer
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=PreciseOptimizer-Setup
SetupIconFile=..\PreciseOptimizer\Assets\precise-logo.ico
UninstallDisplayIcon={app}\PreciseOptimizer.exe
UninstallDisplayName=Precise Optimizer
PrivilegesRequired=admin
WizardStyle=modern
Compression=lzma2/max
SolidCompression=no
LZMAUseSeparateProcess=yes
InternalCompressLevel=max
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=force
CloseApplicationsFilter=PreciseOptimizer.exe
VersionInfoVersion={#MyAppVersion}.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: checkedonce

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Precise Optimizer"; Filename: "{app}\PreciseOptimizer.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Precise Optimizer"; Filename: "{app}\PreciseOptimizer.exe"; Tasks: desktopicon; WorkingDir: "{app}"

[Run]
Filename: "{app}\PreciseOptimizer.exe"; Description: "Launch Precise Optimizer"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
end;
