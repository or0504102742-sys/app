#define AppName "Galaxy Buds AI Studio"
#define AppVersion "1.0.0"
#define AppPublisher "Community Project"
#define AppExeName "Start-Studio.bat"

[Setup]
AppId={{7D4A2D82-9E4B-4D7B-AB31-2E21D1B86F41}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\Galaxy Buds AI Studio
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64
OutputDir=.
OutputBaseFilename=Galaxy-Buds-AI-Studio-Setup-Windows-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#AppName}
Uninstallable=yes

[Languages]
Name: "hebrew"; MessagesFile: "compiler:Languages\Hebrew.isl"

[Tasks]
Name: "desktopicon"; Description: "יצירת קיצור דרך בשולחן העבודה"; GroupDescription: "קיצורי דרך:"; Flags: unchecked

[Files]
Source: "galaxy-buds-ai-studio\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: ".gitignore,BUILD-INFO.txt"

[Icons]
Name: "{group}\Galaxy Buds AI Studio"; Filename: "{sys}\cmd.exe"; Parameters: "/c """"{app}\Start-Studio.bat"""""; WorkingDir: "{app}"; IconFilename: "{sys}\shell32.dll"; IconIndex: 167
Name: "{autodesktop}\Galaxy Buds AI Studio"; Filename: "{sys}\cmd.exe"; Parameters: "/c """"{app}\Start-Studio.bat"""""; WorkingDir: "{app}"; IconFilename: "{sys}\shell32.dll"; IconIndex: 167; Tasks: desktopicon

[UninstallDelete]
Type: filesandordirs; Name: "{app}\__pycache__"

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
  if not IsWin64 then
  begin
    MsgBox('ההתקנה מיועדת ל-Windows 64-bit.', mbError, MB_OK);
    Result := False;
  end;
end;
