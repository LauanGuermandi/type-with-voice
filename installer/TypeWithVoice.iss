; Built by installer/build.ps1, which passes AppVersion and AppFiles.
; Installs for the current Windows user, without administrator rights. The text model goes inside; the app downloads the voice files of the language.

#define AppName "Type With Voice"

[Setup]
AppId={{7C0B6B0B-5B0E-4C55-9C7D-2F1D3B1E8A64}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppName}
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName}
VersionInfoVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
AppMutex=TypeWithVoice.Running
SetupIconFile=..\src\TypeWithVoice.App\Brand\logo.ico
WizardSmallImageFile=logo.png
WizardStyle=modern
UninstallDisplayIcon={app}\TypeWithVoice.exe
UninstallDisplayName={#AppName}
OutputDir=..\artifacts
OutputBaseFilename=TypeWithVoice-Setup
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
pt.DeleteData=Apagar também os arquivos de idioma, os termos e as configurações?%n%nOs arquivos de idioma ocupam até 1,4 GB e podem ser baixados de novo.
en.DeleteData=Also delete the language files, the terms and the settings?%n%nThe language files take up to 1.4 GB and can be downloaded again.

[Files]
Source: "{#AppFiles}\*"; DestDir: "{app}"; Excludes: "\runtimes\linux*,\runtimes\osx*,\runtimes\android*,\runtimes\win-arm64*"; Flags: ignoreversion recursesubdirs
Source: "..\models\text.gguf"; DestDir: "{app}"; Flags: ignoreversion nocompression
Source: "THIRD-PARTY.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE-Apache-2.0.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\TypeWithVoice.exe"

[Run]
Filename: "{app}\TypeWithVoice.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall)
    and (SuppressibleMsgBox(CustomMessage('DeleteData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(ExpandConstant('{localappdata}\TypeWithVoice'), True, True, True);
end;
