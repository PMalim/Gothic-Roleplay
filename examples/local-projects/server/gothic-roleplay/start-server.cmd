@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File database\start-database.ps1
.\G2O_Server.x64.exe
pause
