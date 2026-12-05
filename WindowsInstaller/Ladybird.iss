; Ladybird Windows installer (experimental alpha build)
; Expects /DSourceRoot=<folder with bin\ and Install\> /DLauncherDir=<folder with LadybirdLauncher.exe and version.txt>

[Setup]
AppId={{F3A7C2E1-9B4D-4E5F-8C6A-1D2B3A4C5E6F}
AppName=Ladybird
AppVersion=0.1.0-alpha
AppPublisher=Ladybird (experimental build)
DefaultDirName={localappdata}\Programs\Ladybird
DefaultGroupName=Ladybird
PrivilegesRequired=lowest
OutputDir=installer-out
OutputBaseFilename=LadybirdSetup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\bin\ladybird.exe

[Files]
Source: "{#SourceRoot}\bin\*"; DestDir: "{app}\bin"; Flags: recursesubdirs ignoreversion
Source: "{#SourceRoot}\Install\*"; DestDir: "{app}\Install"; Flags: recursesubdirs ignoreversion skipifsourcedoesntexist
Source: "{#LauncherDir}\LadybirdLauncher.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#LauncherDir}\version.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Ladybird"; Filename: "{app}\LadybirdLauncher.exe"; Comment: "Ladybird browser"
Name: "{autodesktop}\Ladybird"; Filename: "{app}\LadybirdLauncher.exe"; Comment: "Ladybird browser"

[Run]
Filename: "{app}\LadybirdLauncher.exe"; Description: "Launch Ladybird"; Flags: postinstall nowait skipifsilent unchecked
