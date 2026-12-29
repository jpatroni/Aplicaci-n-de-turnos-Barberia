@echo off
pwsh -NoProfile -File "%~dp0RevisarSeguridad.ps1"
set "BARBERUP_SEGURIDAD_RESULTADO=%ERRORLEVEL%"
pause
exit /b %BARBERUP_SEGURIDAD_RESULTADO%
