#define Version GetFileVersion("..\..\outputs\AudioToggleTray.exe")
[Setup]
AppId=AudioToggleTray
AppName=Audio Toggle Tray
AppVersion={#Version}
DefaultDirName={localappdata}\Programs\AudioToggleTray
PrivilegesRequired=lowest
OutputDir=..\..\outputs
OutputBaseFilename=AudioToggleTray-Setup
SetupIconFile=app.ico
WizardStyle=modern
UninstallDisplayIcon={app}\AudioToggleTray.exe
AppMutex=Local\AudioToggleTrayF12
[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
[Tasks]
Name: "desktop"; Description: "Crear un acceso directo en el escritorio"
Name: "startup"; Description: "Iniciar con Windows"
[Files]
Source: "..\..\outputs\AudioToggleTray.exe"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Audio Toggle Tray"; Filename: "{app}\AudioToggleTray.exe"
Name: "{userdesktop}\Audio Toggle Tray"; Filename: "{app}\AudioToggleTray.exe"; Tasks: desktop
Name: "{userstartup}\AudioToggleTray"; Filename: "{app}\AudioToggleTray.exe"; Tasks: startup
[Run]
Filename: "{app}\AudioToggleTray.exe"; Flags: nowait postinstall skipifsilent; Description: "Abrir Audio Toggle Tray"
[UninstallDelete]
Type: files; Name: "{app}\AudioToggleTray.exe.previous"
Type: files; Name: "{app}\AudioToggleTray.exe.new"
