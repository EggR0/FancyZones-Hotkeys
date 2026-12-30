[Setup]
AppName=FancyZonesHotkeys
AppVersion=2.0.0
AppPublisher=FancyZonesHotkeys
DefaultDirName={autopf}\FancyZonesHotkeys
DefaultGroupName=FancyZonesHotkeys
OutputDir=dist
OutputBaseFilename=FancyZonesHotkeys_Setup_v2.0.0
SetupIconFile=src\FancyZonesHotkeys\Resources\AppIcon.ico
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
UninstallDisplayIcon={app}\FancyZonesHotkeys.exe
ArchitecturesInstallIn64BitMode=x64compatible

[Files]
Source: "dist\FancyZonesHotkeys.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\AppIcon.png"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "dist\presets.yaml"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\presets_kr.yaml"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "README_kr.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "THIRD-PARTY-NOTICES.md"; DestDir: "{app}\docs"; Flags: ignoreversion

[Icons]
Name: "{group}\FancyZonesHotkeys"; Filename: "{app}\FancyZonesHotkeys.exe"
Name: "{group}\Uninstall FancyZonesHotkeys"; Filename: "{uninstallexe}"

[Registry]
; Automatically register to startup on install, remove on uninstall
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "FancyZonesHotkeys"; ValueData: """{app}\FancyZonesHotkeys.exe"""; Flags: uninsdeletevalue
