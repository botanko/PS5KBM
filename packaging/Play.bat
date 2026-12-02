@echo off
setlocal
cd /d "%~dp0"
if not exist "PS5KBM.exe" (
  echo PS5KBM.exe was not found next to this file.
  echo Re-extract the complete portable folder and keep all files together.
  pause
  exit /b 1
)
start "" "PS5KBM.exe"
