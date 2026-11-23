; Ushqyr Education Suite: the school installer (Inno Setup 6). EDU_PLAN §10.
;
; Build:   "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" Tools\Installer\UshqyrEdu.iss
;          It packs the school build (Builds\School\Windows, made by BuildScript.BuildSchoolWindows);
;          add /DBuildDir=<folder> to pack another build, /DAppVersion=1.6 for another version number.
; Result:  Builds\Installer\Ushqyr_Edu_Setup_<version>.exe
;
; For school IT, without any questions:
;   Ushqyr_Edu_Setup_1.6.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /ALLUSERS
;        /COMPONENTS="seat,programming,video" /TASKS="firewall,desktopicon" /LICENCE="D:\room12.ushqyr-licences"
;   /LICENCE=<file>   a licence (or a room's bundle) put beside the program; each PC takes its own from it.
;   /LOG=<file>       what the installer did.
; Uninstall, silently:  "<folder>\unins000.exe" /VERYSILENT            (keeps the class data and the settings)
;                       "<folder>\unins000.exe" /VERYSILENT /REMOVEDATA (removes them too)
;
; The firewall rule needs an administrator (/ALLUSERS, or "Install for all users" in the wizard). Without it the
; simulator still runs; Windows then asks the first time a class or a race is opened on the teacher's PC.

#define AppName "Ushqyr"
#ifndef AppVersion
  #define AppVersion Trim(FileRead(FileOpen(AddBackslash(SourcePath) + "..\..\Version.txt")))
#endif
#define AppPublisher "Multimedia Lab, SDU University"
#define AppExe "Ushqyr.exe"
#ifndef BuildDir
  ; The school build: nothing in it can reach the internet (Docs/edu/school_build.md).
  #define BuildDir "..\..\Builds\School\Windows"
#endif
#define ThirdParty "..\..\ThirdParty\edu"
#define RuleName "Ushqyr simulator"

[Setup]
; The same AppId as the plain installer: one copy of the simulator on a PC, and upgrades find it.
AppId={{6E0C5B6A-3F7D-4C1B-9A55-0F2E8C3D7A41}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppComments=Виртуальный тренажёр для подготовки операторов БПЛА
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\..\Builds\Installer
OutputBaseFilename=Ushqyr_Edu_Setup_{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
LZMANumBlockThreads=4
WizardStyle=modern
SetupIconFile=..\Icon\Ushqyr.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
CloseApplications=yes
SetupLogging=yes

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
english.CompSeat=The simulator (a student's seat and the teacher's console)
russian.CompSeat=Симулятор (место ученика и пульт учителя)
english.CompProgramming=Programming tools: Python for students' programs (about 120 MB)
russian.CompProgramming=Средства программирования: Python для программ учеников (около 120 МБ)
english.CompVideo=Video export of replays: ffmpeg (about 130 MB)
russian.CompVideo=Экспорт повторов в видео: ffmpeg (около 130 МБ)
english.TaskFirewall=Allow the simulator through the Windows firewall on private and domain networks (for classes and races on the school's network)
russian.TaskFirewall=Разрешить симулятор в брандмауэре Windows для частных и доменных сетей (для занятий и гонок в сети школы)
english.KeepData=Keep the class data (students, results, replays) and the settings on this PC?
russian.KeepData=Сохранить на этом компьютере данные класса (ученики, результаты, повторы) и настройки?

[Types]
Name: "full"; Description: "{code:FullName}"
Name: "custom"; Description: "{code:CustomName}"; Flags: iscustom

[Components]
Name: "seat"; Description: "{cm:CompSeat}"; Types: full custom; Flags: fixed
Name: "programming"; Description: "{cm:CompProgramming}"; Types: full
Name: "video"; Description: "{cm:CompVideo}"; Types: full

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "firewall"; Description: "{cm:TaskFirewall}"; Check: IsAdminInstallMode

[InstallDelete]
; An older copy's program files go first: installed over the ordinary build, its internet libraries would otherwise
; stay in the folder (they are not loaded, but the school build must not have them). No user data lives here.
Type: filesandordirs; Name: "{app}\Ushqyr_Data"
Type: filesandordirs; Name: "{app}\MonoBleedingEdge"
Type: filesandordirs; Name: "{app}\D3D12"

[Files]
; The whole player except Unity's debug-symbols folders (not for shipping).
Source: "{#BuildDir}\*"; DestDir: "{app}"; Components: seat; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "Ushqyr_BackUpThisFolder_ButDontShipItWithYourGame,Ushqyr_BurstDebugInformation_DoNotShip"
; Python for students' programs, with numpy and pymavlink. OpenCV is left out (the customer's choice; the image
; helpers of the gaterush package need numpy alone), and so are the downloaded wheels and compiled caches.
Source: "{#ThirdParty}\python\*"; DestDir: "{app}\Python"; Components: programming; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "cv2,opencv_python_headless-*,*.whl,__pycache__,*.pyc"
; ffmpeg (LGPL build) with its licence text, started as a separate program.
Source: "{#ThirdParty}\ffmpeg\*"; DestDir: "{app}\ffmpeg"; Components: video; Flags: ignoreversion recursesubdirs createallsubdirs
; What comes from others, and under which terms.
Source: "..\..\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Components: seat; Flags: ignoreversion
; A licence given on the command line (/LICENCE=file): one PC's, or a room's bundle.
Source: "{code:LicenceFile}"; DestDir: "{app}"; DestName: "licence.ushqyr-licence"; Flags: external skipifsourcedoesntexist ignoreversion; Check: HasLicenceFile

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autoprograms}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; One rule for the program, in and out, on private and domain networks only: never on a public network.
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#RuleName}"""; Flags: runhidden; Tasks: firewall
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#RuleName}"" dir=in action=allow program=""{app}\{#AppExe}"" profile=private,domain enable=yes"; Flags: runhidden; Tasks: firewall
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#RuleName}"""; Flags: runhidden; RunOnceId: "UshqyrFirewall"; Check: IsAdminInstallMode

[UninstallDelete]
; What the program itself wrote into its own folder (compiled Python files, a licence copied in later).
Type: filesandordirs; Name: "{app}\Python"
Type: files; Name: "{app}\licence.ushqyr-licence"
Type: dirifempty; Name: "{app}"

[Code]
function FullName(Param: String): String;
begin
  if ActiveLanguage = 'russian' then Result := 'Полная установка' else Result := 'Everything';
end;

function CustomName(Param: String): String;
begin
  if ActiveLanguage = 'russian' then Result := 'Выборочная установка' else Result := 'Choose the parts';
end;

function LicenceFile(Param: String): String;
begin
  Result := ExpandConstant('{param:LICENCE|}');
end;

function HasLicenceFile: Boolean;
begin
  Result := (LicenceFile('') <> '') and FileExists(LicenceFile(''));
end;

function RemoveDataAsked: Boolean;
var
  i: Integer;
begin
  Result := False;
  for i := 1 to ParamCount do
    if CompareText(ParamStr(i), '/REMOVEDATA') = 0 then Result := True;
end;

// The data lives with the Windows user, not with the program: students, results, replays, settings, the licence.
// Uninstalling keeps it unless the person says otherwise (silently: only with /REMOVEDATA).
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  data: String;
  remove: Boolean;
begin
  if CurUninstallStep <> usPostUninstall then exit;
  data := ExpandConstant('{userappdata}\..\LocalLow\Ushqyr');
  if not DirExists(data) then exit;
  if UninstallSilent then
    remove := RemoveDataAsked
  else
    remove := MsgBox(CustomMessage('KeepData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON1) = IDNO;
  if remove then DelTree(data, True, True, True);
end;
