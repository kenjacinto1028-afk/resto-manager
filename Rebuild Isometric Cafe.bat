@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\app\rebuild.ps1" %*
echo.
pause
