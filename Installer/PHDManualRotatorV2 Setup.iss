; PHD Manual ASCOM Rotator V2 Installer
; Inno Setup Script

[Setup]
AppId={{C3D4E5F6-A7B8-9012-CDEF-3456789ABCDE}
AppName=ASCOM PHD Manual Rotator V2 Driver
AppVerName=ASCOM PHD Manual Rotator V2 Driver 2.0.0
AppVersion=2.0.0
AppPublisher=
DefaultDirName="{cf}\ASCOM\Rotator"
DisableDirPage=yes
DisableProgramGroupPage=yes
OutputDir="."
OutputBaseFilename=PHDManualRotatorV2 Setup
Compression=lzma
SolidCompression=yes
UninstallFilesDir="{cf}\ASCOM\Uninstall\Rotator\PHDManualV2"
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\ASCOM.PHDManualV2.Rotator\bin\Release\net48\ASCOM.PHDManualV2.Rotator.dll"; DestDir: "{app}"; Flags: ignoreversion

[Run]
; Register for COM - 32-bit
Filename: "{dotnet4032}\regasm.exe"; Parameters: "/codebase ""{app}\ASCOM.PHDManualV2.Rotator.dll"""; Flags: runhidden 32bit
; Register for COM - 64-bit
Filename: "{dotnet4064}\regasm.exe"; Parameters: "/codebase ""{app}\ASCOM.PHDManualV2.Rotator.dll"""; Flags: runhidden 64bit; Check: IsWin64

[UninstallRun]
; Unregister COM - 32-bit
Filename: "{dotnet4032}\regasm.exe"; Parameters: "-u ""{app}\ASCOM.PHDManualV2.Rotator.dll"""; Flags: runhidden 32bit
; Unregister COM - 64-bit
Filename: "{dotnet4064}\regasm.exe"; Parameters: "-u ""{app}\ASCOM.PHDManualV2.Rotator.dll"""; Flags: runhidden 64bit; Check: IsWin64

[Code]
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
  PlatformVersion: String;
begin
  Result := True;

  if not RegQueryStringValue(HKLM, 'SOFTWARE\ASCOM', 'PlatformVersion', PlatformVersion) then
  begin
    MsgBox('The ASCOM Platform is not installed. Please install the ASCOM Platform before installing this driver.' + #13#10 + #13#10 + 'Download from: https://ascom-standards.org', mbCriticalError, MB_OK);
    Result := False;
  end;
end;
