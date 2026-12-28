@echo off
setlocal
if not exist "%~dp0bin\Release\net48\BarberUP.WhatsApp.Prueba.exe" (
  echo Primero hay que compilar la herramienta en Release.
  pause
  exit /b 2
)
"%~dp0bin\Release\net48\BarberUP.WhatsApp.Prueba.exe" --revisar-emisor
set "BARBERUP_REVISION_RESULTADO=%ERRORLEVEL%"
pause
exit /b %BARBERUP_REVISION_RESULTADO%
