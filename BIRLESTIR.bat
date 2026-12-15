@echo off
rem Indirilen parcalari tek zip dosyasinda birlestirir.
cd /d "%~dp0"
type nul > Uzay-windows.zip
for %%f in (Uzay-windows.zip.0*) do copy /b Uzay-windows.zip + "%%f" Uzay-windows.zip >nul
echo Hazir: Uzay-windows.zip. Simdi zip dosyasini bir klasore cikar ve Uzay.exe dosyasini calistir.
pause
