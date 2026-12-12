@echo off
rem Uzay: SVG çizimlerini oyuna aktarir (art/source -> game/assets/sprites).
rem Cift tikla ya da komut satirindan calistir. Tek parca icin: sanat-export.bat engine_small
cd /d "%~dp0.."
dotnet run --project tools\Uzay.ArtTool -- check
dotnet run --project tools\Uzay.ArtTool -- export %1
pause
