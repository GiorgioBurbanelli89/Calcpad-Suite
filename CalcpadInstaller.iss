; Inno Setup Script para Calcpad (fork de Jorge Burbano) - SELF-CONTAINED
; Empaqueta el publish self-contained (runtime .NET 10 embebido) desde Calcpad\.
; NO requiere instalar .NET en la maquina destino.
; Incluye: fix duplicacion vector/matriz + salida texto/unicode del CLI.
; Genera Installer\Calcpad-Setup-7.6.2.exe

#define MyAppName "Calcpad Suite"
#define MyAppVersion "1.0.0"
#define MyAppIcon "Calcpad.Wpf\resources\calcpad.ico"
#define MyAppPublisher "Jorge Burbano (fork Proektsoft)"
#define MyAppURL "https://github.com/GiorgioBurbanelli89"
#define MyAppExeName "Calcpad.exe"

[Setup]
AppId={{A1B2C3D4-5E6F-7A8B-9C0D-1E2F3A4B5C6D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\Calcpad Suite
DefaultGroupName=Calcpad Suite
AllowNoIcons=yes
OutputDir=.\Installer
OutputBaseFilename=Calcpad-Suite-Setup-{#MyAppVersion}
SetupIconFile={#MyAppIcon}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "fileassoc"; Description: "Asociar archivos .cpd con Calcpad"; GroupDescription: "Asociaciones de archivos:"

[Files]
; WPF self-contained (runtime .NET 10 embebido). Calcpad.Core.dll incluye el fix.
Source: "Calcpad.Wpf\bin\Release\net10.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

; CLI self-contained (salida texto/unicode: Cli.exe file.cpd txt)
Source: "Calcpad.Cli\bin\Release\net10.0\win-x64\publish\*"; DestDir: "{app}\Cli"; Flags: ignoreversion recursesubdirs

; Examples (si existen)
Source: "Examples\*"; DestDir: "{userdocs}\Calcpad\Examples"; Flags: ignoreversion recursesubdirs skipifsourcedoesntexist; Excludes: "*.html,*.py,__pycache__"

; Documentation
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion isreadme skipifsourcedoesntexist

[Dirs]
Name: "{userdocs}\Calcpad"; Flags: uninsalwaysuninstall
Name: "{userdocs}\Calcpad\Examples"; Flags: uninsalwaysuninstall

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Calcpad CLI"; Filename: "{app}\Cli\Cli.exe"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKA; Subkey: "Software\Classes\.cpd"; ValueType: string; ValueName: ""; ValueData: "CalcpadFile"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKA; Subkey: "Software\Classes\CalcpadFile"; ValueType: string; ValueName: ""; ValueData: "Calcpad File"; Flags: uninsdeletekey; Tasks: fileassoc
Root: HKA; Subkey: "Software\Classes\CalcpadFile\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\{#MyAppExeName},0"; Tasks: fileassoc
Root: HKA; Subkey: "Software\Classes\CalcpadFile\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""; Tasks: fileassoc

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
