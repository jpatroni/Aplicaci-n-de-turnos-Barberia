# Recorrido real de TotalManager

Ejecutar en Windows con .NET Framework 4.8, SQL Express y Visual Studio, desde la
raíz del repositorio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas/TotalManagerHttp/TotalManagerHttp.csproj /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\TotalManagerHttp\bin\Debug\PruebasTotalManager.exe'
```

El ejecutable crea una base temporal validada `BarberUP_TM_Test_` y aplica el
esquema de pruebas y las migraciones 07–09 en copias adaptadas a esa base. El primer
acceso global se crea mediante `InicializacionTotalManager`, la operación real de
la herramienta del operador. El resto del personal se crea por el formulario web.
Las contraseñas se generan en memoria y no se imprimen ni incluyen en el informe.

Una instancia propia de IIS Express escucha en `localhost:53621`. No se modifica
la instancia habitual. Se realizan GET/POST normales con cookies y ViewState:

- Inicialización única, login global, protección del panel y respuestas sin caché.
- Altas de dos locales, perfiles fijos, Recepción opcional y campos manipulados.
- Login de las cuentas entregadas y rechazo de accesos globales desde perfiles locales.
- Formularios globales cruzados entre sesiones.
- Carga multipart de una foto desde Administración, edición sin otra foto, intento
  de modificar un barbero ajeno y consulta pública de la imagen.
- Alta de ficha y cuenta Cliente desde Recepción, seguida de su login.
- Pausa, invalidación de sesiones, aislamiento del otro local y reactivación.
- Rechazo de operaciones globales en Datos con una cuenta local.
- Fallo simulado al crear Recepción: se revierten también el local y Administración.
- Revocación de la cuenta global y rechazo de su sesión anterior.

El resultado del 14 de diciembre de 2026 registró **37 comprobaciones correctas**,
incluido el rechazo de promocionar una cuenta Cliente existente a TotalManager.

La ampliación del 15 de diciembre registró **43 comprobaciones correctas** en
`resultado-2026-12-15.json`. Comprueba también los correos del equipo agrupados por
local, la ausencia de contraseñas, hashes y correos de clientes en ese detalle, los
recuentos por barbería y el rechazo del detalle global para perfiles locales. El
alta normaliza enlaces escritos con mayúsculas antes de guardarlos.
Se eliminaron la base, el servidor y la foto temporales. Las 12 fichas, seis cuentas,
nueve turnos, tres barberos y un local habituales se conservaron.

`vista-panel.html` es una captura HTML con datos de prueba y sin campos ocultos,
claves, hashes o cookies. La captura visual con Chrome fue bloqueada por la revisión
automática, sin un motivo más específico; no se ejecutó ni se cambió una política
para ejecutarla. Queda pendiente la inspección visual en navegador.
