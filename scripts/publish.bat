@echo off
rem Builds a Release version into publish\PinList.exe and starts it. These are the same files the installer contains.
rem With Inno Setup 6 installed it also builds the installer, publish\PinList-Setup.exe (see package-windows.ps1).
rem Closes a running instance first so the exe is not locked. Data is already saved.
cd /d "%~dp0.."
taskkill /im PinList.exe /f >nul 2>&1
rem Start from an empty folder, so files from older builds don't pile up
if exist publish rmdir /s /q publish
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0package-windows.ps1" -Out publish -WithApp
if errorlevel 1 (
  echo.
  echo Build failed. Is the .NET 11 SDK installed?  winget install Microsoft.DotNet.SDK.11
  pause
  exit /b 1
)
echo.
echo Done: %cd%\publish\PinList.exe
start "" "publish\PinList.exe"
