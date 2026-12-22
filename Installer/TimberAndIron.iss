; Build the game first (Axe Throwing > Build Windows Game), then compile with Inno Setup 6.
[Setup]
AppName=Timber & Iron
AppVersion=1.0.0
SetupIconFile=TimberAndIron.ico
UninstallDisplayIcon={app}\AxeThrowing.exe
AppPublisher=WilBrown Creative
AppPublisherURL=https://wilbrown.net/timberandiron/
DefaultDirName={autopf}\Timber and Iron
DefaultGroupName=Timber and Iron
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\Build-release
OutputBaseFilename=TimberAndIron-Setup
Compression=lzma2
SolidCompression=yes

[Files]
Source: "..\Build\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion; Excludes: "*DoNotShip*"

[Icons]
Name: "{group}\Timber and Iron"; Filename: "{app}\AxeThrowing.exe"
Name: "{autodesktop}\Timber and Iron"; Filename: "{app}\AxeThrowing.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\AxeThrowing.exe"; Description: "Play Timber & Iron"; Flags: nowait postinstall skipifsilent
