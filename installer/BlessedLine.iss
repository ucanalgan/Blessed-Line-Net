#define AppName "BlessedLine"
#define AppVersion "0.7.1"

[Setup]
AppId={{A8CD5EE4-5B28-471E-9C1B-06155D13D696}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={autopf}\BlessedLine
DefaultGroupName=BlessedLine
SetupIconFile=..\src\BlessedLine.Desktop\Assets\BlessedLine.ico
UninstallDisplayIcon={app}\BlessedLine.exe
OutputDir=..\artifacts\installer
OutputBaseFilename=BlessedLine-0.7.1-win-x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
Compression=lzma2
SolidCompression=yes

[Files]
Source: "..\artifacts\win-x64\Desktop\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
Source: "remove-app-controls.ps1"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\BlessedLine"; Filename: "{app}\BlessedLine.exe"
Name: "{autodesktop}\BlessedLine"; Filename: "{app}\BlessedLine.exe"

[Run]
Filename: "{app}\BlessedLine.exe"; Description: "BlessedLine uygulamasını aç"; Flags: nowait postinstall skipifsilent runasoriginaluser

[UninstallRun]
; Stop the running counter, then remove BlessedLine's firewall and QoS rules so no application stays blocked.
Filename: "{sys}\taskkill.exe"; Parameters: "/IM BlessedLine.exe /F"; Flags: runhidden; RunOnceId: "StopBlessedLine"
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File ""{app}\remove-app-controls.ps1"""; Flags: runhidden waituntilterminated; RunOnceId: "RemoveAppControls"

[UninstallDelete]
Type: files; Name: "{userstartup}\BlessedLine.lnk"
