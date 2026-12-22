; Glow installer. Copies Glow.exe, makes shortcuts, registers autostart, and
; removes everything (incl. AppData + Run key) on uninstall.
; Compile: ISCC.exe installer\glow.iss /DAppVersion=1.0.0 /DSourceExe=path\to\Glow.exe

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

; AppVersion may carry a pre-release suffix (1.2.0-beta.1), which is fine for
; display but not for the Windows VERSIONINFO resource. CI passes the plain
; numeric part separately so the resource always gets something valid.
#ifndef AppVersionNumeric
  #define AppVersionNumeric "1.0.0"
#endif

; Path to the published single-file exe. Override with /DSourceExe in CI.
#ifndef SourceExe
  #define SourceExe "..\src\Glow\bin\Release\net8.0-windows\win-x64\publish\Glow.exe"
#endif

#define AppName "Glow"
#define AppPublisher "Glow"
#define AppExe "Glow.exe"
#define AppId "{{B7A1F2C0-9E3D-4A7B-8C21-5F0E3A9D1C44}"

[Setup]
AppId={#AppId}
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersionNumeric}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
DisableProgramGroupPage=yes
DisableReadyPage=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
OutputDir=Output
OutputBaseFilename=Glow-Setup-{#AppVersion}
PrivilegesRequired=admin
SetupIconFile=..\src\Glow\glow.ico

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "autostart"; Description: "{cm:AutostartDesc}"; GroupDescription: "{cm:AutostartGroup}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Never change a user's startup preference during an unattended update.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; \
    ValueType: string; ValueName: "Glow"; ValueData: """{app}\{#AppExe}"""; \
    Tasks: autostart; Check: not WizardSilent; Flags: uninsdeletevalue

[Run]
; Interactive install: optional "launch now" checkbox on the finish page.
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; \
    Flags: nowait postinstall skipifsilent runasoriginaluser
; Only the in-app updater should relaunch. Fresh unattended installs stay quiet.
Filename: "{app}\{#AppExe}"; Flags: nowait runasoriginaluser; Check: RelaunchAfterUpdate
; Refresh the shell icon cache so the updated icon shows immediately.
Filename: "{sys}\ie4uinit.exe"; Parameters: "-show"; Flags: runhidden runasoriginaluser skipifdoesntexist

[UninstallRun]
; Supersede the old name-wide taskkill in existing append-only uninstall logs.
Filename: "{cmd}"; Parameters: "/D /C exit 0"; Flags: runhidden; RunOnceId: "KillGlow"

[UninstallDelete]
; Wipe any leftover per-user config and the (now empty) install folder.
Type: filesandordirs; Name: "{userappdata}\Glow"
Type: filesandordirs; Name: "{localappdata}\Glow"
Type: dirifempty; Name: "{app}"

[CustomMessages]
english.AutostartDesc=Start Glow automatically when Windows starts
english.AutostartGroup=Startup:
english.AdditionalIcons=Additional shortcuts:
russian.AutostartDesc=Запускать Glow автоматически при старте Windows
russian.AutostartGroup=Автозагрузка:
russian.AdditionalIcons=Дополнительные ярлыки:

[Code]
// Query and close through the same handle. A PID can be reused between
// enumerating processes and opening one, and other apps also use Glow.exe.
function OpenProcess(Access: Cardinal; Inherit: BOOL; PID: Cardinal): THandle;
  external 'OpenProcess@kernel32.dll stdcall';
function QueryFullProcessImageName(Process: THandle; Flags: Cardinal;
  Buffer: String; var Count: Cardinal): BOOL;
  external 'QueryFullProcessImageNameW@kernel32.dll stdcall';
function TerminateProcess(Process: THandle; ExitCode: Cardinal): BOOL;
  external 'TerminateProcess@kernel32.dll stdcall';
function WaitForSingleObject(Handle: THandle; Timeout: Cardinal): Cardinal;
  external 'WaitForSingleObject@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): BOOL;
  external 'CloseHandle@kernel32.dll stdcall';

procedure CloseInstalledGlow;
const
  ProcessAccess = $00101001; // SYNCHRONIZE | QUERY_LIMITED_INFORMATION | TERMINATE
var
  Locator, Services, Matches, Item: Variant;
  I: Integer;
  Handle: THandle;
  Count: Cardinal;
  Target, Image: String;
begin
  Target := ExpandConstant('{app}\{#AppExe}');
  if not FileExists(Target) then Exit;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Services := Locator.ConnectServer('.', 'root\cimv2');
    Matches := Services.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''{#AppExe}''');
    for I := 0 to Matches.Count - 1 do begin
      Item := Matches.ItemIndex(I);
      Handle := OpenProcess(ProcessAccess, False, Item.ProcessId);
      if Handle <> 0 then begin
        try
          Count := 32768;
          SetLength(Image, Count);
          if QueryFullProcessImageName(Handle, 0, Image, Count) then begin
            SetLength(Image, Count);
            if CompareText(Image, Target) = 0 then begin
              Log('Closing ' + Target);
              if TerminateProcess(Handle, 0) then WaitForSingleObject(Handle, 5000);
            end;
          end;
        finally
          CloseHandle(Handle);
        end;
      end;
    end;
  except
    // Let Inno handle locked files if WMI is unavailable.
    Log('Could not check running instances: ' + GetExceptionMessage);
  end;
end;

var
  RestartGlow: Boolean;

function RelaunchAfterUpdate: Boolean;
begin
  Result := RestartGlow;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  UpdateFlag: String;
begin
  // Updaters through 1.2.1 omit the switch. Detect an existing installation
  // before copying any files. Package managers can override with /GLOWUPDATE=0.
  UpdateFlag := ExpandConstant('{param:GLOWUPDATE|}');
  RestartGlow := WizardSilent and ((UpdateFlag = '1') or
    ((UpdateFlag = '') and FileExists(ExpandConstant('{app}\{#AppExe}'))));
  CloseInstalledGlow;
  Result := '';
end;

// On uninstall, remove the autostart value and the app's settings key so nothing
// is left in the registry.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseInstalledGlow;
    RegDeleteValue(HKEY_CURRENT_USER,
      'Software\Microsoft\Windows\CurrentVersion\Run', 'Glow');
    RegDeleteKeyIncludingSubkeys(HKEY_CURRENT_USER, 'Software\Glow');
  end;
end;
