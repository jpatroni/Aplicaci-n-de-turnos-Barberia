# Ejecución de avisos con QStash

La web y SQL inicial ya están en el hosting. La operadora creó su cuenta de
Upstash y conectó el plugin: la lectura de metadatos confirmó QStash Free en ambas
regiones, sin programaciones existentes al comprobarlo. También ejecutó el
esquema adicional 04 en el hosting y compartió el mensaje final de éxito del
26/12/2026 a las 21:06:20, hora de Argentina. La ampliación web ya se publicó y
la web volvió a responder. La operadora completó las variables del programador
inicialmente en modo `verificar` y una llamada firmada de QStash US llegó
correctamente. La programación periódica quedó creada y comprobada. Después,
la operadora pasó a modo `procesar` y se confirmó una entrega real por correo
desde el hosting. La configuración y la entrega WhatsApp siguen pendientes.

La operadora confirmó el agregado en el pool de los datos SMTP de Hostinger:
host, puerto 465, casilla emisora, URL pública HTTPS y contraseña. La herramienta local
`Herramientas/Correos/PrepararClaveHosting.cmd` quedó compilada y comprobada
sin tocar el portapapeles real ni modificar el hosting durante esa comprobación.
La operadora luego la ejecutó, confirmó el guardado del primer
`BARBERUP_RESET_KEY` y agregó `BARBERUP_MAIL_ENABLED=true` en el pool.
La revisión HTTPS de `/RecuperarContrasena.aspx` devolvió 200 y el botón de envío
habilitado, lo que confirma que la web reconoce el formato de la configuración;
no valida por sí sola la autenticación SMTP ni la entrega. Luego la operadora
solicitó recuperación de su cuenta global por el formulario y cambió
`BARBERUP_JOB_MODE` a `procesar`. Se publicó una señal firmada sin reintentos;
QStash registró `DELIVERED` con HTTP 200. Gmail confirmó un mensaje nuevo desde
la casilla emisora, con asunto `Restablecé tu contraseña de BarberUP`, en INBOX
a las 22:58:29 UTC / 19:58:29 de Argentina del 27/12/2026. Solo se consultaron
metadatos del correo de prueba; no se abrió el enlace ni se cambió la contraseña.
Esto confirma autenticación y entrega SMTP desde el hosting. La entrega real de
un recordatorio de turno en su fecha prevista sigue siendo una comprobación
distinta, además de las pruebas SQL de elegibilidad ya realizadas.

Para WhatsApp, la operadora confirmó el agregado de la lista de locales `1`,
Phone Number ID, versión `v25.0`, plantilla e idioma `es_AR`. El token y el flag
`BARBERUP_WHATSAPP_1_ENABLED` siguen pendientes. Se está preparando el acceso de
usuario del sistema de Meta para los activos propios; no se leyó ni se reutilizó
el token temporal antiguo. El emisor configurado sigue siendo el de prueba.

La dueña eligió mantener el costo del alojamiento. [QStash Free](https://upstash.com/pricing/qstash)
incluye actualmente 1.000 entregas HTTP diarias y diez programaciones activas.
Un reloj cada cinco minutos genera 288 llamadas diarias; con dos reintentos por
llamada serían hasta 864 intentos. Son señales de ejecución, no mensajes a clientes.
El costo y las condiciones de los envíos de Meta o del proveedor de correo son
independientes del programador. Este nivel gratuito se usará primero para pruebas.

## Qué ejecuta

`POST https://barberup.online/ProcesarAvisos.ashx`, con cuerpo vacío o `{}`.
El destino no acepta parámetros, datos de clientes ni credenciales en la URL.
La respuesta contiene solo un estado corto, sin destinatarios ni claves.

El handler exige HTTPS y una firma de la cuenta de QStash. Se usa
`System.IdentityModel.Tokens.Jwt` para validar algoritmo, firma, emisor, vigencia
y destino; también se comprueba el hash del cuerpo original. La configuración
admite las claves actual y siguiente para rotación, sin claves de desarrollo ni
fallback a variables del usuario local. Referencia:
[verificación de firmas](https://upstash.com/docs/qstash/howto/signature).

SQL guarda únicamente huellas de firmas para rechazar repeticiones. Una reserva
temporal y un intervalo mínimo coordinan procesos distintos y permiten recuperar
una ejecución abandonada. Un proceso antiguo no puede cerrar la reserva de otro.
El presupuesto de trabajo se comprueba antes de tomar otro pendiente; el cursor
rota entre canales y locales para no postergar siempre el mismo.

En modo `procesar`, cada ciclo puede atender recuperación de contraseñas,
recordatorios por correo y WhatsApp de los locales habilitados explícitamente.
Se reutilizan las colas y sus comprobaciones actuales de vigencia y consentimiento.
Los fallos de un canal no consumen los pendientes del otro. Cada tarea procesa
hasta tres pendientes y el ciclo deja de iniciar trabajo nuevo tras 45 segundos.
Un transporte ya iniciado termina con su propio timeout; no se crea un proceso
permanente ni trabajo desacoplado de la petición en IIS.

## Configuración privada del pool

| Variable | Uso |
| --- | --- |
| `BARBERUP_JOB_ENABLED` | Solo `true` abre el punto de entrada. Por defecto está cerrado. |
| `BARBERUP_JOB_MODE` | `verificar` por defecto; `procesar` habilita el trabajo real. |
| `BARBERUP_JOB_URL` | URL HTTPS canónica indicada arriba. |
| `BARBERUP_QSTASH_CURRENT_SIGNING_KEY` | Clave actual de verificación de la cuenta, ingresada en privado. |
| `BARBERUP_QSTASH_NEXT_SIGNING_KEY` | Clave siguiente de la misma cuenta, ingresada en privado. |
| `BARBERUP_DB_CONNECTION` | Conexión privada del hosting, ya configurada. |
| `BARBERUP_JOB_WHATSAPP_IDS` | Lista explícita de IDs locales, por ejemplo `1`; vacía no procesa WhatsApp. Máximo veinte. |

El token API de QStash sirve para administrar el programador y no es una clave de
verificación: no se necesita en el hosting. No pegar tokens ni signing keys en el
chat, el repositorio, capturas o la URL de la tarea.

El correo conserva las variables de `Herramientas/Correos/README.md`. La clave
de recuperación debe ser la misma que usa la web; ahora el procesador HTTP comparte
el entorno del pool. WhatsApp conserva las variables por barbería documentadas en
`Herramientas/WhatsApp/README.md`; incluir un ID en la lista no sustituye el flag
`BARBERUP_WHATSAPP_ID_ENABLED=true`, su configuración completa ni su consentimiento.
No copiar archivos DPAPI de la PC al servidor.

## Orden de activación guiada

1. Crear una cuenta de Upstash usando el plan Free, sin contratar el complemento
   de tareas de SmarterASP. Revisar el plan elegido en su consola.
2. Aplicar `BaseDeDatos/Hosting/04_ProgramadorAvisos.sql` en la base del hosting.
   Mantener 02 sin cambios: ya se ejecutó y su marca es independiente.
3. Preparar y revisar otra publicación Release completa. Debe incluir el handler,
   las bibliotecas JWT y los activos runtime `Microsoft.Bcl.Cryptography.dll` y
   `System.Formats.Asn1.dll` 10.0.0.16, con los redirects del Web.config. Reemplazar
   los archivos con mantenimiento como en el primer despliegue.
4. Configurar en privado las dos signing keys, la URL, el modo `verificar` y al
   final `BARBERUP_JOB_ENABLED=true`. No se inicia ningún transporte en ese modo.
5. Crear una programación dirigida solo a la URL propia: método POST, cuerpo `{}`,
   cron `*/5 * * * *`, máximo dos reintentos y timeout de 120 segundos. QStash añade
   su firma. Hacer una prueba desde su consola y comprobar el estado sin revelar
   las claves. Referencia: [crear una programación](https://upstash.com/docs/qstash/api-reference/schedules/create-a-schedule).
6. Configurar y verificar SMTP desde el servidor y las credenciales/activos de Meta
   del local de prueba. Empezar solo con destinatarios propios autorizados. Los
   tokens temporales de Meta pueden haber vencido; el archivo local no los renueva.
7. Pasar explícitamente a modo `procesar` y comprobar por separado las entregas
   reales por correo y WhatsApp. Habilitar más locales únicamente tras revisar su
   asociación con los activos y permisos de Meta.

La respuesta `OK` confirma un ciclo o una repetición omitida, no la entrega de un
mensaje. La aceptación SMTP o de Meta tampoco confirma lectura. Los estados de
cola deben revisarse por separado; un resultado ambiguo de WhatsApp se conserva
para revisión y no se reenvía automáticamente. La conciliación/webhooks de entrega
de Meta y el monitoreo operativo requieren completar su integración antes de
entregar este flujo a barberías de terceros.

La hora de los turnos sigue siendo Argentina y las colas comparan UTC. El reloj
revisa cada cinco minutos, de modo que la entrega se procesa cerca de las 24 horas
previas, dentro de la ventana existente. Los límites y disponibilidad del plan
gratuito y las colas deben observarse durante la prueba; no ofrece puntualidad
exacta ni se activa al guardar una preferencia del cliente.

## Preparación local comprobada

El 26/12/2026 pasaron 55 comprobaciones del programador y 213 regresiones de los
procesadores, recuperación y permisos del panel. La auditoría de dependencias no
informó vulnerabilidades conocidas; el detector de secretos no encontró nuevas
coincidencias en el árbol ni en el historial dentro de su alcance configurado.
Esto no sustituye las comprobaciones de configuración y entrega en producción.

Se generó una publicación Release nueva en
`%USERPROFILE%\Documents\BarberUP-Publicacion\Avisos-QStash-20261226`.
El ZIP `BarberUP-avisos-QStash-20261226.zip` tiene aproximadamente 52 MiB y
contiene 135 archivos web, incluido el handler y los activos runtime verificados.
La conexión del Web.config publicado está vacía; se conserva su configuración
privada del pool. El esquema 04 y el archivo de mantenimiento están al lado del
ZIP, fuera de su contenido. No se modificó el perfil de publicación de la usuaria.

La revisión del paquete queda en `revision-publicacion.json` y refleja las
comprobaciones de su preparación local. Durante el recorrido posterior, la
operadora confirmó la copia y descarga del respaldo web `comprimido2.zip`, la
subida del ZIP nuevo a App_Data y la subida del mantenimiento a la raíz del sitio.
La comprobación HTTPS confirmó 503 con la página de mantenimiento esperada.
La cola confirmó extracción correcta en `/barberup` a las 21:56 y la operadora
retiró el mantenimiento. La comprobación HTTPS anónima obtuvo 200 para el inicio
del local y el ingreso, y 405 con `METHOD_NOT_ALLOWED` para GET del handler nuevo.
Después, la operadora agregó `BARBERUP_JOB_MODE=verificar`, la URL canónica,
las dos signing keys de US Region y `BARBERUP_JOB_ENABLED=true`. Una petición
sin firma obtuvo 401 con `UNAUTHORIZED`. Se publicó una única señal `{}` desde
el plugin de QStash US, sin reintentos: el registro mostró `DELIVERED` con HTTP
200 para el destino configurado. Esta comprobación valida el recorrido firmado
hasta el handler y su control SQL en modo de verificación, sin transportes de
correo o WhatsApp.

La operadora creó una programación en US Region para el destino canónico, con
POST, cuerpo `{}`, cron `*/5 * * * *`, dos reintentos y timeout de 120 segundos.
La lectura del plugin confirmó una sola programación, activa, con esos valores
(la API informa el timeout como 120000 milisegundos). La primera ejecución
automática, el 27/12/2026 a las 22:25 UTC / 19:25 de Argentina, figura en el estado
de la programación como `SUCCESS`. No equivale a una entrega de correo o WhatsApp:
el pool continúa en modo `verificar`.

Durante la carga de variables, una captura mostró una clave de firma. Se propuso
rotarla y la operadora decidió continuar sin renovación. No se ejecutó la
herramienta de rotación. Los valores de las claves no se guardan en este documento
ni en el repositorio.
