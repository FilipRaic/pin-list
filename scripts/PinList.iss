; The Windows installer (PinList-Setup.exe), made with Inno Setup 6. scripts\package-windows.ps1 builds it.
; It installs for the current user, so it never asks for an administrator. The user chooses the folder on the first
; install, later versions go to the same one. PinList itself downloads and starts it for an update (UpdateInstaller.cs).

#ifndef AppVersion
  #error AppVersion is missing, build the installer with scripts\package-windows.ps1
#endif
#ifndef SourceDir
  #error SourceDir is missing, build the installer with scripts\package-windows.ps1
#endif

; Another name, id and mutex make a test installer that doesn't touch the PinList installed on this computer
#ifndef AppName
  #define AppName "PinList"
#endif
#ifndef AppGuid
  #define AppGuid "8C0E2D5B-6E0B-4B53-9A55-3B2D6C1F7A41"
#endif
#ifndef ExeName
  #define ExeName "PinList.exe"
#endif
; The mutex of a running PinList (SingleInstance.cs)
#ifndef MutexName
  #define MutexName "Local\PinList.SingleInstance"
#endif
#ifndef SetupName
  #define SetupName "PinList-Setup"
#endif

[Setup]
; Never change the id: Windows finds the installed PinList by it
AppId={{{#AppGuid}}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Filip Raić
AppPublisherURL=https://filipraic.github.io/pin-list/
AppSupportURL=https://filipraic.github.io/pin-list/feedback
AppUpdatesURL=https://github.com/FilipRaic/pin-list/releases
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup

; For the current user only: %LOCALAPPDATA%\Programs\PinList, or the folder the user chooses
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763

; The code below closes PinList itself. Windows would only find a copy that runs from the folder of this install,
; not an old PinList.exe that runs from Downloads.
CloseApplications=no
RestartApplications=no
SetupMutex={#SetupName}

WizardStyle=modern dynamic
SetupIconFile=..\src\PinList\Assets\app.ico
WizardImageFile=installer-image.png
WizardImageFileDynamicDark=installer-image.png
WizardSmallImageFile=..\src\PinList\Assets\icon-256.png
WizardSmallImageFileDynamicDark=..\src\PinList\Assets\icon-256.png
UninstallDisplayIcon={app}\{#ExeName}
UninstallDisplayName={#AppName}
OutputBaseFilename={#SetupName}
Compression=lzma2/max
SolidCompression=yes

[Messages]
UninstalledAll=%1 was removed from your computer.%n%nYour lists were kept, in case you install it again. To delete them too, delete the folder PinList in AppData\Roaming.

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,{#SetupName}.exe"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#ExeName}"

[Registry]
; PinList writes these itself while it runs ("Start with Windows", its name for notifications), so the uninstaller
; removes them
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: dontcreatekey uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\AppUserModelId\{#AppName}"; ValueType: none; Flags: dontcreatekey uninsdeletekey

[Run]
Filename: "{app}\{#ExeName}"; Description: "Start {#AppName}"; Flags: nowait postinstall skipifsilent
; An update from within PinList is silent and passes /START=1
Filename: "{app}\{#ExeName}"; Flags: nowait skipifnotsilent; Check: StartAfterSilentInstall

[Code]
function StartAfterSilentInstall: Boolean;
begin
  Result := ExpandConstant('{param:START|0}') = '1';
end;

function IsRunning: Boolean;
begin
  Result := CheckForMutexes('{#MutexName}');
end;

{ Waits until PinList isn't running. False if it still runs after that time. }
function WaitUntilClosed(Milliseconds: Integer): Boolean;
begin
  while IsRunning and (Milliseconds > 0) do
  begin
    Sleep(100);
    Milliseconds := Milliseconds - 100;
  end;
  Result := not IsRunning;
end;

{ Ends a running PinList, wherever its exe is. It saves every change right away, so no list is lost. }
function ClosePinList: Boolean;
var
  ResultCode: Integer;
begin
  if IsRunning then
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im "{#ExeName}"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Result := WaitUntilClosed(5000);
end;

{ Tries it out: there is no administrator here, so folders like C:\Program Files don't work. }
function CanInstallTo(Dir: String): Boolean;
var
  Probe: String;
begin
  while not DirExists(Dir) and (ExtractFileDir(Dir) <> Dir) do
    Dir := ExtractFileDir(Dir);
  Probe := AddBackslash(Dir) + '~pinlist-setup';
  Result := CreateDir(Probe);
  if Result then
    RemoveDir(Probe);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpSelectDir) and not CanInstallTo(WizardDirValue) then
  begin
    SuppressibleMsgBox('Setup can''t write to this folder. PinList installs without an administrator, so choose a ' +
      'folder that belongs to you, like the suggested one, or one on another drive.', mbError, MB_OK, IDOK);
    Result := False;
  end;
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo,
  MemoGroupInfo, MemoTasksInfo: String): String;
begin
  Result := MemoDirInfo;
  if IsRunning then
    Result := Result + NewLine + NewLine + 'PinList is running:' + NewLine + Space +
      'Setup closes it first. Your lists are saved.';
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  { For an update PinList quits by itself, after a last sync of up to 3 seconds }
  if WizardSilent then
    WaitUntilClosed(10000);
  if not ClosePinList then
    Result := 'PinList is still running. Quit it with its icon in the taskbar, then start Setup again.';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    ClosePinList;
end;
