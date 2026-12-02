@echo off
setlocal
cd /d "%~dp0"

rem Double-click launcher for build.ps1 (uses -SkipTools for a quick rebuild).
rem To rebuild the bundled tools too, remove "-SkipTools" below.

tasklist /FI "IMAGENAME eq PS5KBM.exe" | find /I "PS5KBM.exe" >nul
if errorlevel 1 goto :build

echo PS5KBM is running and locks dist\PS5KBM.exe.
choice /C YN /N /M "Close it and continue? [Y/N]: "
if errorlevel 2 goto :abort
taskkill /IM PS5KBM.exe /F >nul 2>&1
timeout /t 1 /nobreak >nul

:build
rem Use Windows PowerShell 5.1's own module paths (a PS 7 PSModulePath can break core cmdlets).
set "PSModulePath=%SystemRoot%\system32\WindowsPowerShell\v1.0\Modules;%ProgramFiles%\WindowsPowerShell\Modules;%USERPROFILE%\Documents\WindowsPowerShell\Modules"
echo.
echo Building PS5KBM.exe ...
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -SkipTools
set "BUILD_RC=%ERRORLEVEL%"

echo.
if "%BUILD_RC%"=="0" (
  echo Build finished successfully.
) else (
  echo Build FAILED with exit code %BUILD_RC%.
)
echo.
pause
exit /b %BUILD_RC%

:abort
echo.
echo Build cancelled. Nothing was changed.
echo.
pause
exit /b 1
