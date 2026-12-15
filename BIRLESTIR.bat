@echo off
rem Parcalari birlestirir: UzayDemo-0.72-Setup.exe ve UzayDemo-0.72-windows.zip
cd /d "%~dp0"
copy /b UzayDemo-0.72-Setup.exe.00 + UzayDemo-0.72-Setup.exe.01 UzayDemo-0.72-Setup.exe >nul
copy /b UzayDemo-0.72-windows.zip.00 + UzayDemo-0.72-windows.zip.01 UzayDemo-0.72-windows.zip >nul
echo Hazir: UzayDemo-0.72-Setup.exe ve UzayDemo-0.72-windows.zip (itch.io icin).
pause
