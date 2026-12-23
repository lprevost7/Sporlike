@echo off
setlocal
cd /d "%~dp0"
set "ENGINE=%USERPROFILE%\Documents\Godot\Godot_v4.7.2-stable_mono_win64.exe"
if not exist "%ENGINE%" (
  where godot.exe >nul 2>nul
  if errorlevel 1 (
    echo Godot .NET 4.7.2 introuvable. Ouvrir project.godot dans Godot .NET.
    pause
    exit /b 1
  )
  set "ENGINE=godot.exe"
)
dotnet build Sporlike.csproj
if errorlevel 1 (
  pause
  exit /b 1
)
"%ENGINE%" --headless --path "%CD%" --import >nul 2>nul
"%ENGINE%" --path "%CD%" %*
