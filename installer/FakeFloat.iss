#define MyAppName "FakeFloat"
#define MyAppPublisher "Pengfei Yang"

#ifndef MyAppVersion
#define MyAppVersion "1.0.1"
#endif

#ifndef PublishDir
#define PublishDir "..\publish\win-x64"
#endif

[Setup]
AppId={{A7C3E9F1-2B84-4D6A-9E15-8F0C1A4B7D29}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/pfyangf/FakeFloat
AppSupportURL=https://github.com/pfyangf/FakeFloat/issues
AppUpdatesURL=https://github.com/pfyangf/FakeFloat/releases
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Output
OutputBaseFilename=FakeFloat-Setup-{#MyAppVersion}
SetupIconFile=..\src\FakeFloat\Assets\fakefloat.ico
UninstallDisplayIcon={app}\FakeFloat.exe
UninstallDisplayName={#MyAppName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
VersionInfoVersion={#MyAppVersion}.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Setup
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
MinVersion=10.0.19041
AllowNoIcons=yes
CloseApplications=yes
RestartApplications=no
SetupLogging=yes
; Shortcuts are created out-of-process in [Code]. In-process [Icons] / IShellLink
; has crashed Setup.exe via virtdisk.dll on some machines during Start Menu creation.

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "create-shortcuts.ps1"; DestDir: "{tmp}"; Flags: deleteafterinstall

; Clean leftovers from FakeFloat 1.0.0 Start Menu group installs / crashes.
[InstallDelete]
Type: files; Name: "{userprograms}\FakeFloat\FakeFloat.lnk"
Type: files; Name: "{userprograms}\FakeFloat\Uninstall FakeFloat.lnk"
Type: files; Name: "{userprograms}\FakeFloat\卸载 FakeFloat.lnk"
Type: dirifempty; Name: "{userprograms}\FakeFloat"

[UninstallDelete]
Type: files; Name: "{userprograms}\FakeFloat.lnk"
Type: files; Name: "{userdesktop}\FakeFloat.lnk"
Type: files; Name: "{userprograms}\FakeFloat\FakeFloat.lnk"
Type: files; Name: "{userprograms}\FakeFloat\Uninstall FakeFloat.lnk"
Type: files; Name: "{userprograms}\FakeFloat\卸载 FakeFloat.lnk"
Type: dirifempty; Name: "{userprograms}\FakeFloat"

[Run]
Filename: "{app}\FakeFloat.exe"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  AppExe, AppDir, StartMenuLnk, DesktopLnk, ScriptPath, Args: String;
  ResultCode: Integer;
begin
  if CurStep <> ssPostInstall then
    Exit;

  AppExe := ExpandConstant('{app}\FakeFloat.exe');
  AppDir := ExpandConstant('{app}');
  StartMenuLnk := ExpandConstant('{userprograms}\FakeFloat.lnk');
  DesktopLnk := ExpandConstant('{userdesktop}\FakeFloat.lnk');
  ScriptPath := ExpandConstant('{tmp}\create-shortcuts.ps1');

  Args :=
    '-NoProfile -ExecutionPolicy Bypass -File "' + ScriptPath +
    '" -AppExe "' + AppExe +
    '" -WorkingDir "' + AppDir +
    '" -StartMenuLnk "' + StartMenuLnk + '"';

  if WizardIsTaskSelected('desktopicon') then
    Args := Args + ' -DesktopLnk "' + DesktopLnk + '"';

  if not Exec('powershell.exe', Args, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
  begin
    Log('Failed to launch shortcut helper.');
    Exit;
  end;

  if ResultCode <> 0 then
    Log('Shortcut helper exited with code ' + IntToStr(ResultCode) + '; install continues.')
  else
    Log('Shortcuts created via out-of-process helper.');
end;

