; Builds the setup program most people download. tools/release.ps1 runs it; by hand:
;   dotnet publish src/BlessedLine.Desktop -c Release -r win-x64 --self-contained true -o artifacts/win-x64/Desktop
;   ISCC installer/BlessedLine.iss
#define AppName "BlessedLine"
#define AppVersion "0.8.1"
#ifndef Source
  #define Source "..\artifacts\win-x64\Desktop"
#endif

[Setup]
AppId={{A8CD5EE4-5B28-471E-9C1B-06155D13D696}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisherURL=https://github.com/ugrqn/Blessed-Line-Net
; Installs for the current user: no administrator prompt, and the in-app updater can write to the folder.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\BlessedLine
DefaultGroupName=BlessedLine
DisableProgramGroupPage=yes
SetupIconFile=..\src\BlessedLine.Desktop\Assets\BlessedLine.ico
UninstallDisplayIcon={app}\BlessedLine.exe
OutputDir=..\artifacts\installer
OutputBaseFilename=BlessedLine-{#AppVersion}-Setup-x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
ShowLanguageDialog=auto
Compression=lzma2
SolidCompression=yes
; The running counter is stopped below; it would only hide in the tray when asked to close.
CloseApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[CustomMessages]
en.OpenApp=Open BlessedLine
tr.OpenApp=BlessedLine uygulamasını aç
en.RulesRemain=BlessedLine's application blocks and limits could not be removed. Windows needs administrator permission for this.%n%nIf they stay, the applications you blocked remain without Internet access. Try again?
tr.RulesRemain=BlessedLine'ın uygulama engelleri ve sınırları kaldırılamadı. Windows bunun için yönetici izni istiyor.%n%nEngeller kalırsa internetini kestiğin uygulamalar bağlanamaz. Yeniden denensin mi?

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
Source: "remove-app-controls.ps1"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\BlessedLine"; Filename: "{app}\BlessedLine.exe"
Name: "{autodesktop}\BlessedLine"; Filename: "{app}\BlessedLine.exe"

[Run]
Filename: "{app}\BlessedLine.exe"; Description: "{cm:OpenApp}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{userstartup}\BlessedLine.lnk"
; Left behind by the in-app updater.
Type: filesandordirs; Name: "{app}\.update"

[Code]
const
  NeedsAdministrator = 3;

procedure StopBlessedLine;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/IM BlessedLine.exe /F', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopBlessedLine;
  Result := '';
end;

function AppControls(const Verb, Mode: String): Integer;
var
  Arguments: String;
begin
  Arguments := '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' +
    ExpandConstant('{app}\remove-app-controls.ps1') + '" -Mode ' + Mode;
  if not ShellExec(Verb, ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'), Arguments, '',
    SW_HIDE, ewWaitUntilTerminated, Result) then Result := -1;
end;

{ Rules, the helper task and its copy belong to the whole PC. Ask for administrator permission only when some exist. }
procedure RemoveAppControls;
begin
  if AppControls('', 'Check') <> NeedsAdministrator then Exit;
  while AppControls('runas', 'Remove') <> 0 do
    if UninstallSilent or (MsgBox(CustomMessage('RulesRemain'), mbConfirmation, MB_YESNO) <> IDYES) then Exit;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep <> usUninstall then Exit;
  StopBlessedLine;
  RemoveAppControls;
end;
