# Recuperación de contraseña por HTTP y SQL

Ejecutar desde la raíz del repositorio, usando MSBuild de Visual Studio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas\RecuperacionHttp\RecuperacionHttp.csproj /restore /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\RecuperacionHttp\bin\Debug\net48\RecuperacionHttp.exe'
```

Requiere SQL Express local y permiso para crear bases temporales. Crea únicamente
`BarberUP_Rec_Test_{12hex}`, verifica su nombre, aplica el esquema aislado y las
migraciones locales 07 a 10. El primer TotalManager usa el inicializador del
operador y las barberías usan el alta HTTP normal. No crea accesos privilegiados
con SQL ni introduce rutas de prueba en la web.

Usa un IIS Express propio en el puerto 53623, con configuración y conexión
explícitas. No detiene el IIS del usuario. Un emisor en memoria reemplaza SMTP;
no se envían correos reales, no se imprime el enlace ni se guardan contraseñas.
La base temporal y el proceso propio se eliminan al finalizar, incluso al fallar.

Cubre solicitudes públicas genéricas, contexto del local, formularios cruzados,
token inválido/vencido/usado, confirmación, cambio HTTP, sesión anterior revocada,
login con contraseña nueva, aviso de cambio, botón anidado de TotalManager,
permisos, pausa del local, cambio de correo, consumo concurrente, reintentos,
reserva del mensaje, límites por origen y configuración del enlace canónico.
El informe JSON contiene solo nombres de comprobaciones y estado de limpieza.

Las pruebas JWT de `Barberia.Api.Tests` verifican por separado la revocación por
versión de credenciales y la emisión de un token nuevo con la versión actual.
Se ejecutan mediante `dotnet run --project Barberia.Api.Tests` (runner xUnit v3).
La autenticación SMTP real y la entrega a la casilla se verifican por separado
mediante una prueba manual. La dueña completó esa prueba local el 15/12/2026 y
confirmó recepción, cambio de contraseña e ingreso posterior correctos.

El 15/12/2026 pasaron 43 comprobaciones de este ejecutor. El manejo del token
en el navegador se comprueba además con
`node Pruebas/RecuperacionHttp/fragmento.test.cjs`.
