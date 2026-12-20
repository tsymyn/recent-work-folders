[Setup]
AppId={{D04442BB-D065-4FCD-B9CC-BC8865DD4B87}
AppName=Recent Work Folders
AppVersion=1.0.0
AppPublisher=tsymyn
AppPublisherURL=https://github.com/tsymyn/recent-work-folders
DefaultDirName={localappdata}\Erickson\WorkFolders
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.19041
WizardStyle=modern
DisableDirPage=yes
DisableProgramGroupPage=yes
OutputDir=artifacts
OutputBaseFilename=Recent-Work-Folders-1.0.0-Setup-x64
SetupIconFile=WorkClock.ico
UninstallDisplayIcon={app}\WorkClock.ico
Compression=lzma2/fast
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
ChangesAssociations=yes
VersionInfoVersion=1.0.0.0

[Tasks]
Name: "startup"; Description: "Start Recent Work Folders when I sign in"
Name: "pin"; Description: "Pin Recent Work Folders to Quick access (English Windows)"
Name: "menu"; Description: "Add New named folder to Explorer's folder background menu"

[Files]
Source: "LICENSE"; DestDir: "{app}"; DestName: "Recent-Work-Folders-LICENSE.txt"; Flags: ignoreversion
Source: "artifacts\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "apps.txt"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "WorkClock.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Recent Work Folders Settings"; Filename: "{app}\WorkFoldersTray.exe"; Parameters: "settings"; IconFilename: "{app}\WorkClock.ico"
Name: "{userprograms}\Recent Work Folders"; Filename: "{app}\WorkFoldersTray.exe"; IconFilename: "{app}\WorkClock.ico"
Name: "{userstartup}\Recent Work Folders"; Filename: "{app}\WorkFoldersTray.exe"; Tasks: startup

[Registry]
Root: HKCU; Subkey: "Software\Classes\Directory\Background\shell\EricksonNamedFolder"; ValueType: string; ValueData: "New named folder..."; Flags: uninsdeletekey; Tasks: menu
Root: HKCU; Subkey: "Software\Classes\Directory\Background\shell\EricksonNamedFolder\command"; ValueType: string; ValueData: """{app}\WorkFoldersTray.exe"" new ""%V\."""; Tasks: menu

[Run]
Filename: "{app}\WorkFoldersTray.exe"; Parameters: "--setup"; Flags: waituntilterminated; Tasks: pin
Filename: "{app}\WorkFoldersTray.exe"; Flags: nowait skipifsilent
Filename: "{app}\WorkFoldersTray.exe"; Parameters: "settings"; Description: "Choose how many folders to show"; Flags: postinstall nowait skipifsilent unchecked

[UninstallRun]
Filename: "{app}\WorkFoldersTray.exe"; Parameters: "--stop"; Flags: waituntilterminated skipifdoesntexist; RunOnceId: "StopWorkFolders"
Filename: "{app}\WorkFoldersTray.exe"; Parameters: "--remove-pin"; Flags: waituntilterminated skipifdoesntexist; RunOnceId: "UnpinWorkFolders"

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
  Exe: String;
begin
  Result := '';
  Exe := ExpandConstant('{app}\WorkFoldersTray.exe');
  if FileExists(Exe) and FileExists(ExpandConstant('{app}\unins000.exe')) then
    Exec(Exe, '--stop', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;
