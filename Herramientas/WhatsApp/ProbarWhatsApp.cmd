@echo off
setlocal
if not exist "%~dp0bin\Release\net48\BarberUP.WhatsApp.Prueba.exe" (
    echo Primero hay que compilar PruebaWhatsApp.csproj en Release.
    pause
    exit /b 1
)
"%~dp0bin\Release\net48\BarberUP.WhatsApp.Prueba.exe"
set "BARBERUP_PRUEBA_RESULTADO=%ERRORLEVEL%"
echo.
pause
exit /b %BARBERUP_PRUEBA_RESULTADO%
