#ifndef AppVersion
  #error Set AppVersion through build-installer.ps1.
#endif
#ifndef PayloadDir
  #error Set PayloadDir through build-installer.ps1.
#endif

[Setup]
AppId={{5AC5AE9F-8C1B-4F80-A80E-1D2491AB7864}
AppName=早睡提醒
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\SleepReminder
DefaultGroupName=早睡提醒
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.17763
OutputBaseFilename=SleepReminder-{#AppVersion}-Setup-win-x64
Compression=lzma2/normal
SolidCompression=yes
UninstallDisplayIcon={app}\SleepReminder.WinUI.exe
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "zhcn"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\早睡提醒"; Filename: "{app}\SleepReminder.WinUI.exe"; WorkingDir: "{app}"
Name: "{group}\早睡提醒 - 就寝记录"; Filename: "{app}\SleepReminder.WinUI.exe"; Parameters: "--journal"; WorkingDir: "{app}"

[Run]
Filename: "https://dotnet.microsoft.com/zh-cn/download/dotnet/11.0"; Description: "打开微软页面下载 .NET 11 Runtime（Windows x64）"; Flags: postinstall shellexec nowait skipifsilent runasoriginaluser; Check: NeedsDotNet
Filename: "{app}\SleepReminder.WinUI.exe"; Description: "启动早睡提醒"; WorkingDir: "{app}"; Flags: postinstall nowait skipifsilent unchecked runasoriginaluser; Check: HasDotNet

[Code]
function HasStableDotNet11(InstallRoot: String): Boolean;
var
  RuntimeFolder: String;
  VersionInfo: TFindRec;
  Patch: String;
  Index: Integer;
  Stable: Boolean;
begin
  Result := False;
  if (InstallRoot = '') or not FileExists(AddBackslash(InstallRoot) + 'dotnet.exe') then
    Exit;
  RuntimeFolder := AddBackslash(InstallRoot) + 'shared\Microsoft.NETCore.App\';
  if FindFirst(RuntimeFolder + '11.0.*', VersionInfo) then
  try
    repeat
      Patch := Copy(VersionInfo.Name, Length('11.0.') + 1, Length(VersionInfo.Name));
      Stable := Patch <> '';
      for Index := 1 to Length(Patch) do
        if (Patch[Index] < '0') or (Patch[Index] > '9') then
          Stable := False;
      if Stable and FileExists(RuntimeFolder + VersionInfo.Name + '\coreclr.dll') then
      begin
        Result := True;
        Exit;
      end;
    until not FindNext(VersionInfo);
  finally
    FindClose(VersionInfo);
  end;
end;

function HasDotNet: Boolean;
var
  RuntimeOverride: String;
  RegisteredRoot: String;
begin
  RuntimeOverride := GetEnv('DOTNET_ROOT_X64');
  if RuntimeOverride = '' then
    RuntimeOverride := GetEnv('DOTNET_ROOT');
  if RuntimeOverride <> '' then
  begin
    Result := HasStableDotNet11(RuntimeOverride);
    Exit;
  end;

  Result := False;
  if RegQueryStringValue(HKLM64, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64',
     'InstallLocation', RegisteredRoot) then
    Result := HasStableDotNet11(RegisteredRoot);
  if not Result then
    Result := HasStableDotNet11(ExpandConstant('{commonpf64}\dotnet'));
end;

function NeedsDotNet: Boolean;
begin
  Result := not HasDotNet;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    if NeedsDotNet then
      Log('.NET 11 x64 runtime missing. The interactive finish page offers the Microsoft download.')
    else
      Log('.NET 11 x64 runtime available.');
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpFinished) and NeedsDotNet then
    WizardForm.FinishedLabel.Caption :=
      '早睡提醒已安装。首次运行需要 .NET 11 Runtime（Windows x64）。' + #13#10 +
      '点击完成后可打开微软下载页面，安装运行时后从开始菜单启动。';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  RunKey, RunCommand, InstalledCommand: String;
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;
  RunKey := 'Software\Microsoft\Windows\CurrentVersion\Run';
  InstalledCommand := '"' + ExpandConstant('{app}\SleepReminder.WinUI.exe') + '" --background';
  if RegQueryStringValue(HKCU, RunKey, 'SleepReminder', RunCommand) and
     (CompareText(RunCommand, InstalledCommand) = 0) then
    RegDeleteValue(HKCU, RunKey, 'SleepReminder');
end;
