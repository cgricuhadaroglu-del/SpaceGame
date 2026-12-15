; Uzay Demo - Windows kurulum paketi (NSIS 3). Linux'ta da derlenir: makensis.
; Kullanım: makensis -DSRC=<UzayDemo.exe'nin klasörü> -DVER=0.72 -DOUT=<çıktı.exe> tools/kurulum/UzayDemo.nsi
; Kullanıcı başına kurar (yönetici izni istemez): %LOCALAPPDATA%\Programs\UzayDemo
; Kayıtlar Godot'un kendi klasöründe durur (%APPDATA%\Godot\app_userdata\Uzay); kaldırınca silinmez,
; demo kaydı tam sürümde devam eder (karar 376).

Unicode true
SetCompressor /SOLID lzma
RequestExecutionLevel user

!ifndef SRC
  !define SRC "..\..\build\demo"
!endif
!ifndef VER
  !define VER "0.72"
!endif
!ifndef ICON
  !define ICON "..\..\game\icon.ico"
!endif
!ifndef OUT
  !define OUT "UzayDemo-Setup.exe"
!endif

!define APP "Uzay Demo"
!define EXE "UzayDemo.exe"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\UzayDemo"

Name "${APP}"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\UzayDemo"
InstallDirRegKey HKCU "Software\UzayDemo" "InstallDir"
BrandingText "${APP} ${VER}"

VIProductVersion "${VER}.0.0"
VIAddVersionKey /LANG=0 "ProductName" "${APP}"
VIAddVersionKey /LANG=0 "FileDescription" "${APP} kurulum / setup"
VIAddVersionKey /LANG=0 "FileVersion" "${VER}"
VIAddVersionKey /LANG=0 "ProductVersion" "${VER}"
VIAddVersionKey /LANG=0 "LegalCopyright" "Uzay"

!include "MUI2.nsh"
!define MUI_ICON "${ICON}"
!define MUI_UNICON "${ICON}"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Turkish"
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_RESERVEFILE_LANGDLL

LangString DESK ${LANG_TURKISH} "Masaüstü kısayolu"
LangString DESK ${LANG_ENGLISH} "Desktop shortcut"

Function .onInit
  !insertmacro MUI_LANGDLL_DISPLAY
FunctionEnd

Function un.onInit
  !insertmacro MUI_UNGETLANGUAGE
FunctionEnd

Section "Uzay Demo" SecMain
  SectionIn RO
  SetOutPath "$INSTDIR"
  ; Eski sürümün dosyalarını temizle (kayıtlar başka klasörde, dokunulmaz)
  RMDir /r "$INSTDIR\data_Uzay_windows_x86_64"
  File "${SRC}\${EXE}"
  File "${SRC}\UzayDemo.pck"
  File /nonfatal "${SRC}\OKU-BENI.txt"
  File /r "${SRC}\data_Uzay_windows_x86_64"

  WriteUninstaller "$INSTDIR\Kaldir.exe"
  CreateDirectory "$SMPROGRAMS\${APP}"
  CreateShortcut "$SMPROGRAMS\${APP}\${APP}.lnk" "$INSTDIR\${EXE}"
  CreateShortcut "$SMPROGRAMS\${APP}\Kaldır - Uninstall.lnk" "$INSTDIR\Kaldir.exe"

  WriteRegStr HKCU "Software\UzayDemo" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${UNKEY}" "Publisher" "Uzay"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\${EXE}"
  WriteRegStr HKCU "${UNKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Kaldir.exe"'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
SectionEnd

Section "$(DESK)" SecDesk
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${EXE}"
SectionEnd

Section "Uninstall"
  Delete "$INSTDIR\${EXE}"
  Delete "$INSTDIR\UzayDemo.pck"
  Delete "$INSTDIR\OKU-BENI.txt"
  Delete "$INSTDIR\Kaldir.exe"
  RMDir /r "$INSTDIR\data_Uzay_windows_x86_64"
  RMDir "$INSTDIR"
  Delete "$DESKTOP\${APP}.lnk"
  RMDir /r "$SMPROGRAMS\${APP}"
  DeleteRegKey HKCU "${UNKEY}"
  DeleteRegKey HKCU "Software\UzayDemo"
SectionEnd
