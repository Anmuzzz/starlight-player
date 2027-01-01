; Inno Setup script for Starlight Player (Windows x64)
; Docs: https://jrsoftware.org/ishelp/
;
; Сборка (из корня репозитория, после windows\build.ps1):
;   .\scripts\build-installer.ps1
;
; Параметры можно переопределить через ISCC /D:
;   /DMyAppVersion=2.0.0 /DSourceDir=C:\path\to\bin /DOutputDir=C:\path\to\dist

#ifndef MyAppVersion
  #define MyAppVersion "2.0.0"
#endif
#ifndef MyAppVersionNumeric
  #define MyAppVersionNumeric "2.0.0.0"
#endif
#ifndef MyAppName
  #define MyAppName "Starlight Player"
#endif
#ifndef MyAppPublisher
  #define MyAppPublisher "Anmuzzz"
#endif
#ifndef MyAppURL
  #define MyAppURL "https://github.com/Anmuzzz/starlight-player"
#endif
#ifndef MyAppExeName
  #define MyAppExeName "Starlight Player.exe"
#endif
#ifndef SourceDir
  #define SourceDir "..\windows\bin"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif
#ifndef SetupIcon
  #define SetupIcon "..\windows\star.ico"
#endif

[Setup]
; Уникальный идентификатор приложения: по нему Windows и Inno Setup узнают
; разные версии одного и того же приложения. Не меняйте его при обновлениях!
AppId={{6B5BEF41-7FEE-45C5-ABE5-9107FE0CDC5B}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
VersionInfoVersion={#MyAppVersionNumeric}
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersionNumeric}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=Установщик {#MyAppName} {#MyAppVersion}

; Установка для текущего пользователя, без прав администратора.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#MyAppName}
DisableDirPage=no
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
AllowNoIcons=yes

; Только 64-битные Windows 10/11 (как и сборка плеера).
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

OutputDir={#OutputDir}
OutputBaseFilename=Starlight-Player-{#MyAppVersion}-Setup
SetupIconFile={#SetupIcon}
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
UninstallDisplaySize=106000

Compression=lzma2/ultra64
SolidCompression=yes
LZMAUseSeparateProcess=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительно:"

[Files]
; Всё содержимое windows\bin: exe, lib (ffmpeg, yt-dlp, DLL), fonts, XAML, лицензии.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Comment: "Starlight Player — музыкальный плеер"
Name: "{group}\Удалить {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Запустить {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Пользовательские данные (медиатека, аккаунты, кэш) в %LOCALAPPDATA%\StarlightNative
; при удалении программы не трогаем — их можно удалить вручную.
Type: filesandordirs; Name: "{app}\lib"
