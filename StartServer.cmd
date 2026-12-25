@echo off
cd /d "%~dp0"
if exist Builds\Server.dll (
 dotnet Builds\Server.dll
) else (
 dotnet run --project Server
)
if errorlevel 1 pause
