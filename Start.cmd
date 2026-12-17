@echo off
setlocal
if exist "%~dp0QuanLySanCauLong.exe" (
  start "" "%~dp0QuanLySanCauLong.exe" %*
  exit /b 0
)
if exist "%~dp0QuanLySanCauLong\bin\Release\QuanLySanCauLong.exe" (
  start "" "%~dp0QuanLySanCauLong\bin\Release\QuanLySanCauLong.exe" %*
  exit /b 0
)
echo Chua co ban build Release. Mo Solution va bam F5, hoac chay Build-Release.ps1.
exit /b 2
