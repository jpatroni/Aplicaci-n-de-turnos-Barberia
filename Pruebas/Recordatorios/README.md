# Recordatorios de turnos: SQL y correo simulado

Ejecutar desde la raíz del repositorio, con MSBuild de Visual Studio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas\Recordatorios\Recordatorios.csproj /restore /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\Recordatorios\bin\Debug\net48\Recordatorios.exe'
```

Requiere SQL Express local y permiso para crear bases temporales. El ejecutor
valida el nombre `BarberUP_Rem_Test_{12hex}`, crea el esquema aislado, aplica las
migraciones 07 a 11 y repite la 11 para comprobar idempotencia. Crea clientes con
el registro normal y reservas con `TurnoDatos.GuardarTurno`. No crea usuarios
privilegiados ni depende de la base de la aplicación.

Cada procesador recibe un reloj de prueba y un emisor en memoria. El tiempo se
adelanta en la prueba sin cambiar el reloj de Windows ni enviar mensajes reales.
La configuración SMTP de la operadora no se lee: se usa configuración ficticia.
La base temporal se elimina incluso si una comprobación falla.

El 15/12/2026 pasaron 42 comprobaciones. Cubren zona horaria y límite de 24 horas,
dos barberías, contenido por local, duplicados, reinicios, cancelación,
reprogramación, regreso al horario original, bajas, cambio de correo,
planificación y envío concurrentes, reintentos, errores permanentes, límite de
intentos, recuperación de una reserva de envío expirada, reservas de último
momento, reservas anteriores a la migración, ventana de una hora, claves
compuestas y comprobación del turno inmediatamente antes de enviar.

El informe JSON contiene solo las comprobaciones y la confirmación de limpieza.
La autenticación SMTP real ya se comprobó en la recuperación de contraseña; la
entrega de un recordatorio de turno requiere una prueba manual por separado.
