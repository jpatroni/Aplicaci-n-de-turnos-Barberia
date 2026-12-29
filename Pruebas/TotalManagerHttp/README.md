# Recorrido real de TotalManager

Ejecutar en Windows con .NET Framework 4.8, SQL Express y Visual Studio, desde la
raíz del repositorio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas/TotalManagerHttp/TotalManagerHttp.csproj /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\TotalManagerHttp\bin\Debug\PruebasTotalManager.exe'
```

El ejecutable crea una base temporal validada `BarberUP_TM_Test_` y aplica el
esquema de pruebas y las migraciones 07–09 y 14 en copias adaptadas a esa base. La 14
se aplica dos veces para comprobar idempotencia. El primer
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

## Configuración pública de cada barbería

La ampliación actual pasó 81 comprobaciones SQL/HTTP en
`resultado-configuracion-locales.json`, conservando el informe histórico anterior.
Incluye los dos accesos a configuración: Administración para el propio local y
TotalManager para el local seleccionado. Datos revalida rol, pertenencia, estado
del local y versión de credenciales; el formulario conserva ViewState y un token
asociado a la cuenta y al local.

Se probaron campos de identidad manipulados, formularios de otra cuenta o local,
ausencia de token, clientes y Recepción, cuentas revocadas y locales pausados.
Dos inicios públicos muestran nombres, teléfonos, WhatsApp, Instagram y horarios
distintos, sin contactos de demostración ni datos cruzados. Un contacto vacío
oculta su enlace; nombres con caracteres HTML se codifican e Instagram admite
solo usuarios o enlaces oficiales.

La disponibilidad, la reserva y la reprogramación respetan la configuración de
días y horas de cada local. Cambiar el horario conserva las reservas confirmadas.
La prueba utiliza datos ficticios, elimina su base, servidor y foto temporales y
no envía correos ni mensajes de WhatsApp.

## Asistencia

`Asistencia.cs` marca turnos como Atendido o No asistió desde la agenda, corrige un
registro y comprueba el contador de visitas de Mi cuenta. También verifica que no se
puedan marcar turnos futuros, cancelados o de otra barbería, y que un turno atendido
siga ocupando su horario. Agrega a la base temporal la restricción `CK_Turnos_Estado`
del hosting para confirmar que no hace falta cambiarla.
