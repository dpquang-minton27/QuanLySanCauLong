@echo off
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tests\Run-SubmissionChecks.ps1"
set "QLSC_RESULT=%ERRORLEVEL%"
echo.
echo Ma ket qua: %QLSC_RESULT%. Mo TestResults trong thu muc du an de xem log.
pause
exit /b %QLSC_RESULT%
