#define Ver FileRead(FileOpen("version.txt"))
[Setup]
AppId=OrbitLAN.14zx
AppName=Orbit LAN
AppVersion={#Ver}
VersionInfoVersion={#Ver}
AppPublisher=14zx
AppPublisherURL=https://github.com/14zx/OrbitLAN
DefaultDirName={localappdata}\Programs\Orbit LAN
DefaultGroupName=Orbit LAN
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
WizardStyle=modern
SetupIconFile=Orbit.ico
UninstallDisplayIcon={app}\OrbitLAN.exe
OutputDir=build
OutputBaseFilename=OrbitLAN-Setup
ChangesAssociations=yes
Compression=lzma2
[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
[CustomMessages]
ru.LanService=Использовать службу Virtual LAN (Windows запросит разрешение при первом подключении)
en.LanService=Use the Virtual LAN service (Windows will ask for approval on first connection)
[Tasks]
Name: lanservice; Description: "{cm:LanService}"; Flags: unchecked; Check: not WizardSilent and not IsUpgrade
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
[Files]
Source: "version.txt"; DestDir: "{localappdata}\OrbitLAN\rooms-v1"; DestName: "use-lan-service"; Tasks: lanservice; Flags: onlyifdoesntexist; Check: not WizardSilent
Source: "build\Microsoft.Web.WebView2.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "build\Microsoft.Web.WebView2.WinForms.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "build\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "build\web\LICENSE.txt"; DestDir: "{app}\licenses"; DestName: "WebView2-LICENSE.txt"; Flags: ignoreversion
Source: "build\web\NOTICE.txt"; DestDir: "{app}\licenses"; DestName: "WebView2-NOTICE.txt"; Flags: ignoreversion
Source: "build\OrbitMesh.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "engine\COPYING"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "engine\NOTICE.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "build\mesh-licenses.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "build\OrbitAdapter.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "build\OrbitLAN.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "version.txt"; DestDir: "{app}"; DestName: "orbit-installed.flag"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Orbit LAN"; Filename: "{app}\OrbitLAN.exe"
Name: "{userdesktop}\Orbit LAN"; Filename: "{app}\OrbitLAN.exe"; Tasks: desktopicon
[Registry]
Root: HKCU; Subkey: "Software\Classes\orbitlan"; ValueType: string; ValueName: ""; ValueData: "URL:Orbit LAN"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\orbitlan"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\orbitlan\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\OrbitLAN.exe"" ""%1"""
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "OrbitLAN"; ValueType: none; Flags: dontcreatekey uninsdeletevalue
[Run]
Filename: "{app}\OrbitLAN.exe"; Description: "{cm:LaunchProgram,Orbit LAN}"; Flags: postinstall nowait skipifsilent
Filename: "{app}\OrbitLAN.exe"; Parameters: "{code:RestartArgs}"; Flags: nowait; Check: IsUpdate
[Code]
function RestartArgs(Param: String): String;
begin
 Result := '';
 if ExpandConstant('{param:ORBITTRAY|0}') = '1' then Result := '--tray';
end;
function IsUpdate: Boolean;
begin
 Result := WizardSilent and (ExpandConstant('{param:ORBITUPDATE|0}') = '1');
end;

function IsUpgrade: Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\OrbitLAN.exe'));
end;
