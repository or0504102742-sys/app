; Inno Setup 6 script: creates a per-user offline Windows installer.
#define MyAppName "Galaxy Buds Studio"
#define MyAppVersion "0.1.0"
#define MyAppPublisher "Galaxy Buds Studio"
#define MyAppExeName "GalaxyBudsStudio.exe"

[Setup]
AppId={{A61D76D7-7E91-4D3A-AF8C-4BDBB1E6A9C2}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\Galaxy Buds Studio
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=GalaxyBudsStudio-Setup-Windows11
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupLogging=yes

[Languages]
Name: "hebrew"; MessagesFile: "compiler:Languages\Hebrew.isl"

[Tasks]
Name: "desktopicon"; Description: "צור קיצור דרך בשולחן העבודה"; GroupDescription: "אפשרויות נוספות:"; Flags: checkedonce

[Files]
Source: "..\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\README-HE.txt"; DestDir: "{app}"; DestName: "קרא-אותי-תחילה.txt"; Flags: ignoreversion
Source: "..\docs\מדריך-GitHub-בעברית.txt"; DestDir: "{app}"; DestName: "מדריך-GitHub-בעברית.txt"; Flags: ignoreversion

[Icons]
Name: "{group}\Galaxy Buds Studio"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\Galaxy Buds Studio"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "הפעל את Galaxy Buds Studio"; Flags: postinstall nowait skipifsilent unchecked
