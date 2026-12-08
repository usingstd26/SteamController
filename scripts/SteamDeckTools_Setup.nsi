!pragma warning error all
!include "MUI2.nsh"
!include "x64.nsh"

Unicode true
Name "Steam Deck Controller"
OutFile "${OUTPUT_FILE}"
InstallDir "$PROGRAMFILES64\Steam Deck Controller"
RequestExecutionLevel admin
SetCompressor /SOLID lzma

VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "Steam Deck Controller"
VIAddVersionKey "FileDescription" "Steam Deck Controller Offline Setup"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Kamil Trzciński and contributors"

!define APP_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\SteamDeckController"
!define VIGEM_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\{9C581C76-2D68-40F8-AA6F-94D3C5215C05}"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE.md"
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

!macro RequireControllerClosed
  System::Call 'kernel32::OpenMutexW(i 0x00100000, i 0, w "Local\SteamDeckToolsMinimal.Controller") p .r0'
  ${If} $0 != 0
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_ICONEXCLAMATION "Exit Steam Deck Controller from its tray menu first, then try again." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
!macroend

!macro SetSetupRuntimeDirectory
  System::Call 'kernel32::SetEnvironmentVariableW(w "DOTNET_BUNDLE_EXTRACT_BASE_DIR", w "$INSTDIR\SetupRuntime") i .r2'
  ${If} $2 == 0
    MessageBox MB_ICONSTOP "Could not set a protected location for the setup runtime." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  System::Call 'kernel32::SetEnvironmentVariableW(w "DOTNET_EnableDiagnostics", w "0") i .r2'
  ${If} $2 == 0
    SetErrorLevel 1
    Abort "Could not secure the startup registration process."
  ${EndIf}
!macroend

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Steam Deck Controller requires 64-bit Windows."
    Abort
  ${EndIf}
  StrCpy $INSTDIR "$PROGRAMFILES64\Steam Deck Controller"
  !insertmacro RequireControllerClosed
FunctionEnd

Section "ViGEmBus driver (required for Handheld)" DriverSection
  SetRegView 64
  ReadRegStr $0 HKLM "${VIGEM_KEY}" "DisplayVersion"
  ${If} $0 != "1.22.0"
    SetRegView 32
    ReadRegStr $0 HKLM "${VIGEM_KEY}" "DisplayVersion"
    SetRegView 64
  ${EndIf}
  ${If} $0 == "1.22.0"
    DetailPrint "ViGEmBus 1.22.0 is already installed."
  ${Else}
    SetOutPath "$INSTDIR"
    File /oname=ViGEmBus-Setup.exe "${VIGEM_SETUP}"
    ClearErrors
    ExecWait '"$INSTDIR\ViGEmBus-Setup.exe" /exenoui /qn /norestart' $0
    ${If} ${Errors}
      StrCpy $0 "launch failed"
    ${EndIf}
    Delete "$INSTDIR\ViGEmBus-Setup.exe"
    ${If} $0 == 3010
    ${OrIf} $0 == 1641
      SetRebootFlag true
    ${ElseIf} $0 != 0
      MessageBox MB_ICONSTOP "ViGEmBus installation failed ($0). If an older driver is installed, uninstall it and try again." /SD IDOK
      SetErrorLevel 1
      Abort
    ${EndIf}
  ${EndIf}
SectionEnd

Section "Steam Deck Controller"
  SectionIn RO
  SetRegView 64
  SetShellVarContext all
  SetOutPath "$INSTDIR"
  Delete "$INSTDIR\hidapi.dll"
  File "${BUILD_DIR}\SteamController.exe"
  File "${BUILD_DIR}\LICENSE.md"
  File "${BUILD_DIR}\THIRD-PARTY-NOTICES.txt"
  File "${BUILD_DIR}\steam-controller.md"
  File "${BUILD_DIR}\shortcuts.md"
  SetOutPath "$INSTDIR\Notices"
  File "${BUILD_DIR}\Notices\LICENSE"
  File "${BUILD_DIR}\Notices\LICENSE.TXT"
  File "${BUILD_DIR}\Notices\THIRD-PARTY-NOTICES.TXT"
  File "${BUILD_DIR}\Notices\ViGEmBus-LICENSE.txt"
  File "${BUILD_DIR}\Notices\ViGEmClient-LICENSE.txt"
  File "${BUILD_DIR}\Notices\Nefcon-LICENSE.txt"
  File "${BUILD_DIR}\Notices\NSIS-LICENSE.txt"
  File "${BUILD_DIR}\Notices\zlib-LICENSE.txt"

  SetOutPath "$INSTDIR"
  CreateShortcut "$SMPROGRAMS\Steam Deck Controller.lnk" "$INSTDIR\SteamController.exe"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKLM "${APP_KEY}" "DisplayName" "Steam Deck Controller"
  WriteRegStr HKLM "${APP_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${APP_KEY}" "DisplayIcon" "$INSTDIR\SteamController.exe"
  WriteRegStr HKLM "${APP_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${APP_KEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegDWORD HKLM "${APP_KEY}" "NoModify" 1
  WriteRegDWORD HKLM "${APP_KEY}" "NoRepair" 1
SectionEnd

Var StartAtSignIn

Section "Run on startup (Desktop and Xbox mode)"
  StrCpy $StartAtSignIn "1"
SectionEnd

Section "-Apply startup choice"
  StrCpy $0 "--unregister-startup"
  ${If} $StartAtSignIn == "1"
    StrCpy $0 "--register-startup"
  ${EndIf}
  !insertmacro SetSetupRuntimeDirectory
  ClearErrors
  ExecWait '"$INSTDIR\SteamController.exe" $0' $1
  ${If} ${Errors}
  ${OrIf} $1 != 0
    DetailPrint "Could not apply the startup choice through Windows Task Scheduler."
    MessageBox MB_ICONEXCLAMATION "Steam Deck Controller was installed, but setup could not change its Windows startup task. Check that Task Scheduler is running and retry setup." /SD IDOK
    SetErrorLevel 1
  ${EndIf}
  RMDir /r "$INSTDIR\SetupRuntime"
SectionEnd

Function un.onInit
  StrCpy $INSTDIR "$PROGRAMFILES64\Steam Deck Controller"
  !insertmacro RequireControllerClosed
FunctionEnd

Section "Uninstall"
  !insertmacro SetSetupRuntimeDirectory
  ClearErrors
  ExecWait '"$INSTDIR\SteamController.exe" --unregister-startup' $0
  ${If} ${Errors}
  ${OrIf} $0 != 0
    MessageBox MB_ICONSTOP "Setup could not remove the Steam Deck Controller sign-in task. Check that Task Scheduler is running and retry uninstalling." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  RMDir /r "$INSTDIR\SetupRuntime"

  SetRegView 64
  SetShellVarContext all
  Delete "$SMPROGRAMS\Steam Deck Controller.lnk"
  Delete "$INSTDIR\SteamController.exe"
  Delete "$INSTDIR\hidapi.dll"
  Delete "$INSTDIR\LICENSE.md"
  Delete "$INSTDIR\THIRD-PARTY-NOTICES.txt"
  Delete "$INSTDIR\steam-controller.md"
  Delete "$INSTDIR\shortcuts.md"
  Delete "$INSTDIR\Notices\LICENSE"
  Delete "$INSTDIR\Notices\LICENSE.TXT"
  Delete "$INSTDIR\Notices\THIRD-PARTY-NOTICES.TXT"
  Delete "$INSTDIR\Notices\ViGEmBus-LICENSE.txt"
  Delete "$INSTDIR\Notices\ViGEmClient-LICENSE.txt"
  Delete "$INSTDIR\Notices\Nefcon-LICENSE.txt"
  Delete "$INSTDIR\Notices\NSIS-LICENSE.txt"
  Delete "$INSTDIR\Notices\zlib-LICENSE.txt"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR\Notices"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "${APP_KEY}"
SectionEnd
