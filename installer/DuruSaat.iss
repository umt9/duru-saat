#ifndef AppVersion
  #error AppVersion is required
#endif
#ifndef Payload
  #error Payload is required
#endif

[Setup]
AppId=DuruSaat.Windows.Screensaver
AppName=Duru Saat
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}.0
AppPublisher=Duru Saat
AppPublisherURL=https://github.com/umt9/duru-saat
DefaultDirName={localappdata}\Duru Saat
DefaultGroupName=Duru Saat
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=Duru-Saat-Kurulum-x64
SetupIconFile=..\windows-src\Flipqlo\DuruSaat.ico
UninstallDisplayIcon={app}\Duru Saat Ayarlari.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaüstüne kısayol ekle"; Flags: unchecked

[Files]
Source: "{#Payload}\Flipqlo.exe"; DestDir: "{app}"; DestName: "Duru Saat Ayarlari.exe"; Flags: ignoreversion
Source: "{#Payload}\Flipqlo.exe"; DestDir: "{app}"; DestName: "Flipqlo.scr"; Flags: ignoreversion
Source: "{#Payload}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Payload}\dotnet-*.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Duru Saat Ayarları"; Filename: "{app}\Duru Saat Ayarlari.exe"; Parameters: "/c"; WorkingDir: "{app}"
Name: "{userdesktop}\Duru Saat"; Filename: "{app}\Duru Saat Ayarlari.exe"; Parameters: "/c"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Duru Saat Ayarlari.exe"; Parameters: "/c"; Description: "Duru Saat Ayarları’nı aç"; Flags: nowait postinstall skipifsilent

[Code]
const
  DesktopKey = 'Control Panel\Desktop';
  PolicyKey = 'Software\Policies\Microsoft\Windows\Control Panel\Desktop';
  SelectedSaver = 'SCRNSAVE.EXE';
  ScreenSaveActive = 'ScreenSaveActive';
  SetScreenSaverActive = $0011;
  SaveAndNotify = $0003;

function SystemParametersInfo(Action, Parameter: Cardinal; Data: LongWord; Flags: Cardinal): Boolean;
  external 'SystemParametersInfoW@user32.dll stdcall';

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Selected: String;
  ResultCode: Integer;
begin
  if CurUninstallStep <> usUninstall then
    Exit;

  { Restore with the same ownership and timeout checks as the settings panel. }
  if Exec(ExpandConstant('{app}\Duru Saat Ayarlari.exe'), '--restore-on-uninstall',
          ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    if ResultCode = 0 then
      Exit;

  { Damaged installation. Only remove this exact path, never another saver. }
  Log('Duru Saat settings helper unavailable. Checking the selected path.');
  if not RegQueryStringValue(HKCU, DesktopKey, SelectedSaver, Selected) then
    Exit;

  if CompareText(Selected, ExpandConstant('{app}\Flipqlo.scr')) <> 0 then
    Exit;

  if RegValueExists(HKCU, PolicyKey, SelectedSaver) or
     RegValueExists(HKCU, PolicyKey, ScreenSaveActive) or
     RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Policies\System',
                    'NoDispScrSavPage') then
    Exit;

  SystemParametersInfo(SetScreenSaverActive, 0, 0, SaveAndNotify);
  RegDeleteValue(HKCU, DesktopKey, SelectedSaver);
  if not UninstallSilent then
    MsgBox('Önceki ekran koruyucu geri yüklenemedi. Windows ayarlarını kontrol et.',
           mbInformation, MB_OK);
end;
