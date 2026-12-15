# Correos de BarberUP: diseño y estado

Actualizado el 15 de diciembre de 2026.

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

Pendientes de implementación; son el siguiente bloque después de verificar recuperación.

- Un proceso del servidor prepara el aviso para unas 24 horas antes de cada turno.
  Debe interpretar la fecha en la zona horaria del negocio y programar en UTC,
  aunque el servidor del hosting se encuentre en otro país.
- Registrar una clave única por barbería, turno y fecha de la reserva. La cola de
  envíos debe persistir en SQL y coordinar ejecuciones simultáneas y reintentos.
- Antes de enviar, comprobar que el local, cliente, barbero y servicio pertenezcan
  a la misma barbería y que el turno siga confirmado con la misma fecha. Cancelar
  avisos pendientes cuando el turno ya no corresponda.
- El mensaje incluye nombre del local, día, hora, servicio y barbero. Enviar a una
  sola persona; no agrupar destinatarios de distintos clientes o barberías.
- Definir el tratamiento de turnos creados o reprogramados con menos de 24 horas:
  una confirmación inmediata puede cubrirlos, sin fingir un recordatorio anterior.
- Probar reinicios, reprogramación, cancelación, bajas, zonas horarias, reintentos
  y aislamiento entre locales con un emisor de prueba, sin mandar correos reales.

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
