; Script de Instalador Inno Setup 6 para ZyncPOS
; Empresa: Urbanzync SpA (Chile)
; Nota: NO incluye pos_database.db para proteger los datos existentes en actualizaciones.

#define MyAppName "ZyncPOS"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Urbanzync SpA"
#define MyAppExeName "ZyncPOS.exe"

[Setup]
AppId={{8F4E2B1A-9C3D-4E7B-A123-7D8E9F0A1B2C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=..\dist
OutputBaseFilename=ZyncPOS_Setup
SetupIconFile=..\Resources\zyncpos.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
CloseApplications=yes

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "firewall"; Description: "Habilitar puerto 5000 en Firewall para celulares y tablets"; GroupDescription: "Red y dispositivos:"

[Files]
Source: "..\dist\ZyncPOS_Release\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.db,*.db-wal,*.db-shm,*.pdb,Backups\*"

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Resources\zyncpos.ico"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Resources\zyncpos.ico"; Tasks: desktopicon

[Run]
Filename: "netsh"; Parameters: "advfirewall firewall delete rule name=""ZyncPOS_Tablet_5000"""; Flags: runhidden; Tasks: firewall
Filename: "netsh"; Parameters: "advfirewall firewall add rule name=""ZyncPOS_Tablet_5000"" dir=in action=allow protocol=TCP localport=5000"; Flags: runhidden; Tasks: firewall
Filename: "netsh"; Parameters: "advfirewall firewall delete rule name=""ZyncPOS_App"""; Flags: runhidden; Tasks: firewall
Filename: "netsh"; Parameters: "advfirewall firewall add rule name=""ZyncPOS_App"" dir=in action=allow program=""{app}\{#MyAppExeName}"""; Flags: runhidden; Tasks: firewall
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
