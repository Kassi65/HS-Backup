; Inno-Setup-Skript für HS-Backup (Inno Setup 6).
; Wird von build.ps1 aufgerufen, das Version und Quellordner übergibt:
;   ISCC.exe /DAppVersion=2.0.0 /DSourceDir=<Paketordner> /DOutputDir=<dist> HS-Backup.iss

#ifndef AppVersion
  #error AppVersion fehlt – bitte über build.ps1 bauen.
#endif
#ifndef SourceDir
  #error SourceDir fehlt – bitte über build.ps1 bauen.
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

#define AppName "HS-Backup"
#define AppExe  "HS-Backup.exe"

[Setup]
; Die AppId darf sich nie ändern – sie verbindet Updates und Deinstallation mit früheren Versionen.
AppId={{C98D9B5F-2C8F-43E8-B446-8C3706EC9637}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=HubeSoft
AppPublisherURL=https://hubesoft.de
AppSupportURL=https://hubesoft.de
AppUpdatesURL=https://github.com/Kassi65/HS-Backup/releases/latest
AppCopyright=Copyright © 1999–2026 HubeSoft – MIT License
AppComments={cm:AppComment}
VersionInfoVersion={#AppVersion}
VersionInfoCompany=HubeSoft
VersionInfoDescription={#AppName} Setup
VersionInfoProductName={#AppName}

; Ohne Administratorrechte für den aktuellen Benutzer installieren;
; im Dialog kann man stattdessen „für alle Benutzer“ wählen (dann mit Adminrechten).
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DefaultDirName={autopf}\HubeSoft\{#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}

; HS-Backup ist ein 64-Bit-Programm
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

LicenseFile=..\LICENSE.txt
SetupIconFile=..\src\HSBackup\app.ico
WizardStyle=modern
OutputDir={#OutputDir}
OutputBaseFilename={#AppName}_Setup
Compression=lzma2/max
SolidCompression=yes
; Läuft die App beim Update noch, wird sie zum Schließen aufgefordert
CloseApplications=yes

; Sprache der Installation: nach der Windows-Sprache vorausgewählt, umstellbar.
; Die erste Sprache (Englisch) gilt, wenn Windows eine andere nutzt.
ShowLanguageDialog=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[CustomMessages]
en.AppComment=Fast backup for Windows: backs up files and folders
de.AppComment=Schnelles Backup für Windows: sichert Dateien und Ordner
es.AppComment=Copia de seguridad rápida para Windows: guarda archivos y carpetas
fr.AppComment=Sauvegarde rapide pour Windows : sauvegarde fichiers et dossiers

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{cm:AppComment}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{cm:AppComment}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
