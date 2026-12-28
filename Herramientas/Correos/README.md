# Correo de recuperación: configuración privada

Esta herramienta es del operador. No se publica dentro de la carpeta web.
La web guarda solicitudes en SQL; un procesador separado envía los pendientes.
Los recordatorios de turnos tienen su propio modo de ejecución, descrito abajo.

Estado al 15/12/2026: la dueña configuró la casilla y verificó manualmente el
recorrido local completo con entrega real a Gmail, cambio de contraseña e ingreso
posterior. Esta configuración no se publicó en el hosting. Los pasos siguientes
permiten repetir la configuración cuando sea necesario.

## Para probar en esta computadora

1. Compilar `Herramientas/Correos/Correos.csproj` con MSBuild de Visual Studio
   (`/restore /t:Build /p:Configuration=Debug`). El script local de esquema 10
   ya se aplicó sobre `BarberiaDB` el 15/12/2026.
2. Abrir `ConfigurarCorreo.cmd`. Aceptar la casilla
   `barberup.consultas@barberup.online` y la dirección local sugerida si la web
   sigue en `http://localhost:62418/`. Escribir la contraseña **de la casilla**
   cuando la consola lo pida; no se muestra. Escape cancela.
3. La herramienta autentica por TLS con `smtp.hostinger.com:465`, sin enviar
   mensajes. Si falla, no reemplaza la configuración anterior. Si funciona,
   guarda las variables en el perfil privado del usuario de Windows, fuera
   del código. Los procesos con variables propias ya definidas tienen prioridad;
   reiniciarlos si estaban utilizando una configuración anterior.
4. Abrir `IniciarCorreosLocales.cmd` y mantener esa consola ejecutándose durante
   la prueba. Consulta la cola cada 30 segundos. Ctrl+C detiene el procesador.
5. En la web, usar «Olvidé mi contraseña» o el botón del equipo en TotalManager.
   El correo llegará a la dirección real de esa cuenta. Durante pruebas locales
   solo funciona en esta computadora: el enlace usa `localhost`.

No hace falta ingresar contraseñas de clientes en la herramienta. La clave SMTP
y la clave HMAC no se imprimen, no se incluyen en informes y no se guardan en Git.
Las variables de entorno son configuración privada del operador; un proceso con
acceso al mismo usuario puede leerlas. No equivalen a una bóveda de secretos.

## Activar recordatorios locales

La casilla ya configurada se reutiliza. Compilar `Correos.csproj` en Release
(`/restore /t:Build /p:Configuration=Release`) y abrir en el Explorador de Windows
`IniciarRecordatoriosLocales.cmd`. El script ejecuta
`bin\Release\net48\BarberUP.Correos.exe recordatorios --local` y consulta cada
30 segundos. Mantener esa consola abierta y detenerla con Ctrl+C.

El proceso anterior de recuperación sigue funcionando por separado. La versión
Release permite compilar el modo nuevo sin cerrar el procesador Debug que ya
estaba ejecutándose. No ejecutar dos copias innecesariamente. Ambos modos usan
la misma conexión y casilla configuradas, y tienen colas SQL independientes.

El nuevo modo procesa las reservas elegibles de todos los locales activos de la
base local y envía al correo vigente de cada ficha de cliente. Un aviso incluye
local, fecha, hora de Argentina, barbero, servicio y el enlace del propio local.
Las reservas hechas o reprogramadas con menos de 24 horas no tienen ese aviso.
La cola permite recuperar una interrupción de hasta una hora desde la fecha de
envío prevista; después descarta el aviso. No se generaron ni enviaron recordatorios
para los datos reales durante las pruebas automáticas.

Las colas y los procesadores ya están incluidos en la publicación web del hosting.
El recorrido actual utiliza QStash y un handler firmado, en modo `verificar`;
la conexión periódica ya se comprobó. Durante el recorrido posterior se completó
SMTP, se pasó a `procesar` y se verificó una entrega de recuperación desde el
hosting al Gmail de la operadora, en INBOX, el 27/12/2026 a las 19:58:29 de
Argentina. La entrega de un recordatorio real a las 24 horas de su turno se
verifica por separado. Ver `Herramientas/Programador/README.md`.
Como alternativa para otros servidores, `recordatorios --servidor` exige una
conexión explícita y un proceso permanente. La consola local sirve para desarrollo.

## Variables del servidor

Para la primera configuracion de `BARBERUP_RESET_KEY` del hosting, compilar
`Correos.csproj` en Release y abrir `PrepararClaveHosting.cmd`. Genera 32 bytes
aleatorios con la funcion de la aplicacion, codifica en Base64 y copia el valor
sin imprimirlo ni guardarlo en un archivo. Excluye el contenido del historial y
de Cloud Clipboard mediante las marcas de Windows. Pegar directamente en el
campo Valor del pool; no enviar capturas con ese campo visible.

Esta operacion no lee ni cambia la clave local, no consulta SQL, no autentica
SMTP y no configura el hosting. Cada ejecucion genera una clave nueva: usarla
para preparar el primer valor y conservar luego la configuracion del pool. No
volver a generar y reemplazar una clave ya en uso como parte de una prueba normal.
Web y procesador HTTP comparten la misma variable del pool.

`BarberUP.Correos comprobar-clave-hosting` verifica el formato y las marcas de
privacidad del objeto preparado, sin leer ni modificar el portapapeles real.
La compilacion Release y esa comprobacion terminaron correctamente durante la
preparacion del hosting. El generador real queda para el paso guiado de pegado;
la comprobacion no genera ni guarda la clave que usara el servidor.

| Nombre | Uso |
| --- | --- |
| `BARBERUP_MAIL_ENABLED` | `true` para permitir solicitudes y procesar correos. |
| `BARBERUP_MAIL_HOST` | `smtp.hostinger.com`. |
| `BARBERUP_MAIL_PORT` | `465` TLS implícito o `587` STARTTLS obligatorio. |
| `BARBERUP_MAIL_FROM` | Dirección completa de la casilla emisora. |
| `BARBERUP_MAIL_PASSWORD` | Contraseña privada de esa casilla. |
| `BARBERUP_PUBLIC_URL` | URL canónica HTTPS, por ejemplo `https://barberup.online/`. |
| `BARBERUP_RESET_KEY` | Clave aleatoria de 32 bytes en Base64, compartida por web y procesador. |
| `BARBERUP_DB_CONNECTION` | Conexión privada de la base que usan ambos procesos. |

El configurador genera la clave HMAC una vez y la reutiliza. Debe respaldarse de
forma privada y compartirse con el procesador; rotarla cancela los correos de
recuperación que aún no se enviaron. Un token ya enviado se comprueba contra su
hash SQL hasta que vence, se usa o cambia la cuenta. La rotación de esta clave
no sustituye revocar solicitudes en SQL cuando haya una incidencia.

`BarberUP.Correos procesar --local` envía un lote de hasta cinco mensajes desde
la base local. `escuchar --local` repite esa operación. Esos modos fijan la
conexión a `BarberiaDB` local y no usan la conexión del hosting.

`procesar --servidor` y `escuchar --servidor` exigen una conexión explícita de
proceso. No usar estos modos hasta preparar la migración y el entorno de producción.
Esos modos de consola requieren que el servidor mantenga el proceso con las
mismas variables. En el hosting actual, el handler firmado de QStash reutiliza
los procesadores y el entorno del pool sin una consola permanente. Ese handler
no acepta destinatarios ni un envío arbitrario desde el navegador. Comenzar en
modo de verificación y comprobar SMTP antes de permitir el procesamiento real.

La aceptación SMTP no confirma lectura ni llegada a la bandeja principal.
Los fallos transitorios se reintentan; un fallo ambiguo después de la aceptación
puede duplicar un mensaje. La reserva impide dos envíos simultáneos normales,
pero SMTP no ofrece entrega exactamente una vez.
