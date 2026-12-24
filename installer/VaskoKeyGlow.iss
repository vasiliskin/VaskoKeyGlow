; VaskoKeyGlow — скрипт установщика Inno Setup
; Сборка: iscc /DAppVersion=0.8.0 installer/VaskoKeyGlow.iss
#ifndef AppVersion
  #define AppVersion "0.8.0"
#endif

[Setup]
AppName=VaskoKeyGlow
AppVersion={#AppVersion}
AppPublisher=vasiliskin
DefaultDirName={localappdata}\Programs\VaskoKeyGlow
DefaultGroupName=VaskoKeyGlow
OutputDir=Output
OutputBaseFilename=VaskoKeyGlow-{#AppVersion}-setup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
WizardStyle=modern
SetupIconFile=..\assets\icon.ico
; Перед заменой файлов закрыть запущенное приложение
CloseApplications=yes
CloseApplicationsFilter=VaskoKeyGlow.exe
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Ярлык на рабочий стол"; Flags: unchecked
Name: "autorun"; Description: "Запускать с Windows"; Flags: unchecked

[Files]
Source: "..\publish\VaskoKeyGlow.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\VaskoKeyGlow"; Filename: "{app}\VaskoKeyGlow.exe"
Name: "{autodesktop}\VaskoKeyGlow"; Filename: "{app}\VaskoKeyGlow.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; \
    ValueName: "VaskoKeyGlow"; ValueData: """{app}\VaskoKeyGlow.exe"""; \
    Flags: uninsdeletevalue; Tasks: autorun

[Run]
Filename: "{app}\VaskoKeyGlow.exe"; Description: "Запустить VaskoKeyGlow"; \
    Flags: postinstall nowait skipifsilent unchecked
