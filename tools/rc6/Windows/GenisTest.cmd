@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -File "%~dp0Test.ps1" -Extended
if errorlevel 1 echo Test tamamlanamadi. Yukaridaki mesaji kontrol edin.
pause
