# Pruebas del programador

Desde la raíz del repositorio, compilar con MSBuild de Visual Studio 18:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas/ProgramadorAvisos/ProgramadorAvisos.csproj /restore /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\ProgramadorAvisos\bin\Debug\net48\ProgramadorAvisos.exe'
```

Genera claves ficticias en memoria y valida firmas con la biblioteca real de
Microsoft. Comprueba rotación, destino, emisor, algoritmo, vigencia y cuerpo;
el handler se prueba con solicitudes controladas antes de configurar SQL.

Crea solo una base local `BarberUP_Job_Test_<12hex>` desde el esquema original y
las migraciones de hosting adaptadas al nombre temporal. Comprueba idempotencia,
reservas concurrentes, repetición de firmas, intervalos, recuperación de reservas
vencidas, cierre por propietario, rotación de tareas y fallo independiente de
los canales. Los transportes reales no se ejecutan.

También inicia una instancia propia y oculta de IIS Express en
`https://localhost:44394`, con certificado validado y archivos temporales privados.
Realiza POST HTTPS firmados contra el handler compilado y la base descartable;
todos los canales están desactivados o en modo de verificación. Así se comprueba
la carga efectiva de las bibliotecas runtime de Web Forms, además de las pruebas
en proceso. No se cambia el IIS Express habitual.

El resultado se guarda en `resultado.json`, sin claves, JWT ni conexiones privadas.
Al terminar restaura las variables del proceso, detiene su IIS y elimina únicamente
su base temporal validada. No consulta la base del hosting, no crea tareas externas
y no envía correos ni mensajes reales.

La preparación del 26/12/2026 completó **55 comprobaciones correctas**. También
pasaron las regresiones de recordatorios por correo (42), WhatsApp (47),
recuperación HTTP (43) y TotalManager/configuración de locales (81): **268
comprobaciones en total**, sin transportes reales. Las bases y los servidores
temporales propios se eliminaron al terminar.
