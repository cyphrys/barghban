Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\BarghBan"
Name "برق‌بان"
OutFile "..\..\out\BarghBan-Setup.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\BarghBan"
SetCompressor /SOLID lzma
ManifestDPIAware true
VIProductVersion "1.4.2.0"
VIAddVersionKey "ProductName" "BarghBan"
VIAddVersionKey "FileDescription" "BarghBan Setup"
VIAddVersionKey "FileVersion" "1.4.2"
VIAddVersionKey "LegalCopyright" "© 2026 Cyphrys"
VIAddVersionKey "CompanyName" "Cyphrys"
!define MUI_ICON "..\App\app.ico"
!define MUI_UNICON "..\App\app.ico"
!define MUI_WELCOMEPAGE_TITLE "نصب برق‌بان"
!define MUI_WELCOMEPAGE_TEXT "برق‌بان پیام‌های خاموشی را از بله می‌خواند، از ۱۵ دقیقه پیش از قطع برق هشدار می‌دهد و رایانه را به‌موقع خاموش می‌کند.$\r$\n$\r$\nنصب فقط برای همین کاربر ویندوز است و دسترسی مدیر نمی‌خواهد. اگر نسخهٔ قبلی نصب باشد، تنظیمات و نشست بله حفظ می‌شود."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "برق‌بان نصب شد"
!define MUI_FINISHPAGE_TEXT "برای شروع، وارد بله شوید و گفت‌وگوی @barghemanbot را انتخاب کنید. برق‌بان از این پس با ویندوز اجرا می‌شود."
!define MUI_FINISHPAGE_RUN "$INSTDIR\BarghBan.exe"
!define MUI_FINISHPAGE_RUN_TEXT "اجرای برق‌بان"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Farsi"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "برق‌بان به ویندوز ۶۴ بیتی نیاز دارد."
    Abort
  ${EndIf}
  FindFirst $0 $1 "$PROGRAMFILES64\dotnet\shared\Microsoft.WindowsDesktop.App\10.*"
  FindClose $0
  ${If} $1 == ""
    MessageBox MB_ICONSTOP "ابتدا .NET Desktop Runtime 10 (x64) را از سایت مایکروسافت نصب کنید: dotnet.microsoft.com/download/dotnet/10.0" /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Section
  SetOutPath "$INSTDIR"
  ; Ask a running copy to close itself; this also cancels a shutdown it has armed.
  InitPluginsDir
  File "/oname=$PLUGINSDIR\BarghBan.exe" "..\..\out\app\BarghBan.exe"
  ExecWait '"$PLUGINSDIR\BarghBan.exe" --quit' $0
  Sleep 700
  ClearErrors
  File "..\..\out\app\BarghBan.exe"
  ${If} ${Errors}
    MessageBox MB_ICONSTOP "برق‌بان هنوز باز است. از آیکن کنار ساعت «بستن کامل برنامه» را بزنید و دوباره نصب کنید." /SD IDOK
    Abort
  ${EndIf}
  ; Windows remembers an icon by its file path, so a new icon needs a new file name.
  File "/oname=shield.ico" "..\App\app.ico"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\برق‌بان.lnk" "$INSTDIR\BarghBan.exe" "" "$INSTDIR\shield.ico"
  CreateShortcut "$DESKTOP\برق‌بان.lnk" "$INSTDIR\BarghBan.exe" "" "$INSTDIR\shield.ico"
  WriteRegStr HKCU "${KEY}" "DisplayName" "برق‌بان (BarghBan)"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\shield.ico"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "1.4.2"
  WriteRegStr HKCU "${KEY}" "Publisher" "Cyphrys"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "EstimatedSize" 2400
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0x1000, p 0, p 0)'
SectionEnd

Section "Uninstall"
  ExecWait '"$INSTDIR\BarghBan.exe" --quit' $0
  Sleep 700
  ClearErrors
  Delete "$INSTDIR\BarghBan.exe"
  ${If} ${Errors}
    MessageBox MB_ICONSTOP "برق‌بان هنوز باز است. از آیکن کنار ساعت «بستن کامل برنامه» را بزنید و دوباره امتحان کنید." /SD IDOK
    Abort
  ${EndIf}
  Delete "$INSTDIR\shield.ico"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\برق‌بان.lnk"
  Delete "$DESKTOP\برق‌بان.lnk"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "BarghBan"
  DeleteRegKey HKCU "${KEY}"
  MessageBox MB_YESNO|MB_DEFBUTTON2 "تنظیمات، فهرست خاموشی‌ها و نشست بله هم از این رایانه پاک شود؟" /SD IDNO IDNO keep
  RMDir /r "$LOCALAPPDATA\BarghBan"
  keep:
SectionEnd
