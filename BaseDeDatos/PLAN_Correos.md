# Correos de BarberUP: diseño y estado

Actualizado el 20 de diciembre de 2026.

Remitente elegido por la dueña: `barberup.consultas@barberup.online`, en Hostinger.
La recuperación, la cola persistente y el cliente SMTP están implementados localmente.
El 15/12/2026 la dueña configuró la casilla con la herramienta privada y activó
el procesador local. Se verificó la autenticación SMTP con Hostinger y la entrega
real a Gmail. La usuaria confirmó que pudo restablecer su contraseña y volver a
ingresar. Los ensayos automáticos usan un emisor simulado, sin correos reales.

## Panel de soporte

Implementado: TotalManager puede desplegar los datos de cada local, ver los correos
de Administración y Recepción, su estado y los recuentos de clientes, barberos,
servicios y turnos. El modelo de soporte está separado del modelo público y no
incluye contraseñas, hashes ni correos de clientes. Datos exige la cuenta global
vigente antes de consultar esa información.

## Restablecimiento de contraseña

La recuperación permite elegir una contraseña nueva. La clave actual no se
puede recuperar a partir del hash ni se mostrará en el panel.

Implementado:

1. «Olvidé mi contraseña» en el ingreso, con respuesta genérica para cuentas
   existentes y desconocidas, y límites de solicitudes por cuenta y origen.
2. Solicitudes con token criptográfico, asociado en el servidor a la cuenta y su
   barbería, de uso único y vencimiento de 30 minutos. Guardar su hash y no registrar
   el token en diagnósticos ni exponerlo a TotalManager.
3. Enlace generado con la URL pública configurada, sin confiar en el Host de la
   petición. Usar HTTPS en producción, respuestas sin caché y protección contra
   filtración del token por referer o registros del servidor.
4. Formulario para escribir y confirmar la nueva contraseña. Consumir el token y
   cambiar la clave en una transacción; invalidar las sesiones web y tokens JWT
   anteriores y las otras solicitudes de recuperación de esa cuenta.
5. «Enviar restablecimiento» desde el equipo de cada barbería en TotalManager.
   Volver a validar el rol global y la pertenencia de la cuenta seleccionada dentro
   de la operación. El destinatario se obtiene de la cuenta en SQL.

El script `10_Local_RecuperacionContrasenas.sql` agrega la versión de credenciales,
las solicitudes, los límites por origen y la cola de recuperación. Ya se aplicó
localmente; es idempotente y no cambia las contraseñas existentes. Las sesiones
anteriores a esta versión deben volver a iniciar sesión.

El enlace tiene una referencia pública en el query y el token en el fragmento
`#token=...`. Un script propio mueve el secreto al cuerpo POST y limpia el fragmento
con `history.replaceState`; no se envía en el GET ni se guarda en registros de URL.
El GET no consume la solicitud. El hash SHA-256 se almacena junto con un nonce
aleatorio; solo el procesador con la clave HMAC privada puede reconstruir el token.
No se almacena el texto del correo ni se muestra el enlace en TotalManager.

`Notificaciones` separa configuración, criptografía, servicio, transporte SMTP y
procesador. La web solo encola; el procesador reclama mensajes con una reserva de
cinco minutos, revalida la cuenta y aplica hasta cinco intentos con espera creciente.
Los errores persistidos contienen solo su categoría, sin texto SMTP ni credenciales.
Un aviso sin token confirma que se cambió la contraseña. El formato SMTP es texto
simple y cada mensaje tiene un único destinatario.

El botón global se muestra al estar configurado el correo. No permite cambiar
destinatarios ni seleccionar clientes, cuentas globales o parejas usuario/local
incoherentes. La recuperación pública también conserva la verificación de cuenta,
ficha y barbería activas. Los formularios tienen protección por sesión y no se cachean.

La configuración y la ejecución se explican en `Herramientas/Correos/README.md`.
El plan de hosting todavía no ejecuta este procesador y estos cambios no se desplegaron.

Verificación automática local del 15/12/2026: 43 comprobaciones HTTP/SQL de recuperación,
43 de TotalManager y 114 pruebas habituales de la API correctas; comprobación
JavaScript del manejo del fragmento correcta. Las bases temporales se eliminaron
y los procesos IIS de prueba se detuvieron. No se modificaron contraseñas reales.

Verificación manual posterior, confirmada por la usuaria el 15/12/2026:
solicitud desde la web local, entrega real del enlace, cambio de contraseña e
ingreso con la contraseña nueva correctos. El procesador consulta pendientes
cada 30 segundos; la recepción puede demorar por el procesamiento de los
proveedores. La prueba local requiere mantener el procesador ejecutándose y
no activa los correos en el hosting.

Referencia: [OWASP Forgot Password Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html).

## Recordatorios de turnos

Requisito confirmado por la dueña el 19/12/2026: conservar los recordatorios por
correo además de incorporar WhatsApp. WhatsApp no reemplaza al correo. Cada
canal debe llevar su estado de envío por separado: enviar o fallar por uno no
debe consumir ni bloquear el pendiente del otro. El canal WhatsApp requiere
el consentimiento del cliente y su integración propia antes de habilitarse.
La versión actual de `ProcesadorRecordatorios` sigue siendo de correo.

El 19/12/2026 se implementó la cola independiente de WhatsApp (script 13) y
su procesador por barbería. Se verificaron 47 comprobaciones con SQL real y
emisores simulados, incluido procesar el mismo turno por correo después de
WhatsApp sin consumir el pendiente del otro canal. No se conectó un transporte
real ni se activó un programador. Ver `Herramientas/WhatsApp/PLANTILLA_RecordatorioTurno.md`.

El 20/12/2026 la plantilla propia de WhatsApp pasó a activa y la dueña confirmó
la recepción de un mensaje manual desde la consola C#, con seis datos ficticios
y el idioma `es_AR`. Ese ensayo no consultó una reserva ni procesó la cola SQL.
La programación automática de WhatsApp y su despliegue siguen pendientes; el
canal de correo conserva su cola independiente y requiere su propia prueba manual
de recordatorio.

Implementados localmente el 15/12/2026. La migración
`11_Local_RecordatoriosTurnos.sql` ya se aplicó en `BarberiaDB`, sin cambiar las
reservas existentes. La activación del procesador de recordatorios se realiza
por separado; el proceso de recuperación que ya estaba abierto no cambia de función.

- `RecordatorioTurnoDatos` prepara la cola y `ProcesadorRecordatorios` envía los
  pendientes. El aviso se programa 24 horas antes de `FechaHora`, interpretada en
  `Argentina Standard Time`, y se guarda en UTC. Esta versión está destinada a
  barberías de Argentina; todavía no hay selección de zona por local.
- La clave única por barbería, turno y fecha evita programar dos veces el mismo
  aviso. La cola SQL coordina planificadores y reservas de envío, con cinco minutos
  de reserva por procesador y un máximo de cinco intentos. Los reintentos esperan
  dos minutos multiplicados por el número de intento.
- Antes de enviar, comprobar que el local, cliente, barbero y servicio pertenezcan
  a la misma barbería y que el turno siga confirmado con la misma fecha. Cancelar
  avisos pendientes cuando el turno ya no corresponda.
- El mensaje incluye nombre del local, día, hora, servicio y barbero. Enviar a una
  sola persona; no agrupar destinatarios de distintos clientes o barberías.
- Los turnos creados o reprogramados con menos de 24 horas no generan este aviso.
  Una confirmación inmediata queda fuera de esta versión. `AgendaActualizadaUtc`
  registra cuándo se creó o cambió la agenda; las reservas anteriores a la
  migración conservan NULL y se incorporan solo si aún están a 24 horas o más.
- Si un proceso se detiene, se recuperan envíos dentro de una hora desde la fecha
  programada. Al superar ese margen se descartan, para no enviar un recordatorio
  de 24 horas cuando el turno ya está próximo. Reprogramar cancela el aviso viejo;
  volver al horario original puede reactivar un único aviso todavía no enviado.
- Las decisiones de agenda usan `HorarioTurnos.Ahora`, incluidas cancelación y
  reprogramación, en lugar de depender de la hora local del servidor de aplicación
  o SQL. La conversión de fechas usa las reglas de zona de Windows/SQL Server.

Verificación: 42 comprobaciones con SQL real y emisor simulado en
`Pruebas/Recordatorios`. Cubren horario, límites, reinicios, reprogramación,
cancelación, bajas, correo vigente, concurrencia, reservas de envío, fallos y
aislamiento entre dos locales. La base temporal se eliminó y no se enviaron
recordatorios reales. Falta la prueba manual de un recordatorio y el despliegue.

Regresiones después del cambio: 43 comprobaciones de recuperación y 43 de
TotalManager correctas. Las compilaciones de la web en Debug y del procesador
en Release finalizaron correctamente. Las bases temporales se eliminaron y
solo quedó ejecutándose el IIS Express habitual de la usuaria.

Referencias técnicas: [conversión de zona en SQL Server](https://learn.microsoft.com/sql/t-sql/queries/at-time-zone-transact-sql),
[conversión explícita en .NET](https://learn.microsoft.com/dotnet/api/system.timezoneinfo.converttimetoutc).

SMTP no garantiza por sí mismo una entrega exactamente una vez. La cola puede
impedir programar dos veces el mismo aviso, pero debe contemplar un fallo ocurrido
después de que el servidor de correo lo aceptó y antes de registrar el resultado.

## Conexión y programación pendientes

Hostinger documenta `smtp.hostinger.com`, puerto 465 con TLS implícito, o 587 con
STARTTLS. La autenticación usa la dirección completa y la contraseña de esa casilla;
el remitente debe coincidir con ella. La contraseña se configurará de forma privada
en el equipo o servidor y no se guardará en el repositorio.

Referencias: [configuración SMTP de Hostinger](https://www.hostinger.com/support/1575756-how-to-get-email-account-configuration-details-for-hostinger-email/),
[errores de envío y autenticación](https://www.hostinger.com/support/how-to-fix-smtp-email-sending-errors-on-hostinger/).

Para el cliente SMTP, Microsoft recomienda una biblioteca como MailKit para nuevo
desarrollo: [documentación de SmtpClient](https://learn.microsoft.com/dotnet/api/system.net.mail.smtpclient).

La programación debe funcionar sin depender de que la computadora de la dueña o
la página del navegador estén abiertas. SmarterASP documenta tareas básicas para
planes .NET Premium o superiores, con llamadas GET y una frecuencia mínima de
15 minutos. Hay que comprobar el plan contratado y elegir un mecanismo protegido
compatible o un programador externo. No publicar un endpoint de envío sin protección
ni poner credenciales en la URL de una tarea.

Referencia: [tareas programadas de SmarterASP](https://www.smarterasp.net/support/kb/a2385/how-to-schedule-a-task.aspx).
