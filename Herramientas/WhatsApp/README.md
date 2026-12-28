# Prueba privada de WhatsApp desde C#

## Configurar un emisor local sin enviar mensajes

El 19/12/2026 se agregaron `ConfigurarWhatsApp.cmd` y `RevisarWhatsApp.cmd`.
Ambos se abren con doble clic desde el Explorador de Windows después de compilar
en Release con el comando de preparación de abajo. Abrir el archivo desde el
editor de Codex muestra su código, no ejecuta la consola.

La configuración es local y de operador confiable. No representa el alta de
una barbería cliente en Meta, ni sustituye los permisos de TotalManager o el
onboarding oficial de una cuenta de terceros.

1. Abrir `ConfigurarWhatsApp.cmd` y elegir el ID local. La herramienta comprueba
   que el local siga activo en `BarberiaDB` de SQL Express y muestra su nombre.
2. Ingresar el Phone Number ID del emisor, la versión de API, nombre exacto de
   la plantilla de seis variables e idioma. El token se pega en el aviso privado,
   sin eco ni límite fijo de longitud; no se recibe por argumentos ni en el chat.
3. Se realiza una única consulta **GET** al ID de emisor de Meta, con el token
   en la cabecera Bearer. No se usa `/messages` ni se procesan turnos. El acceso
   de lectura no prueba permiso de envío, aprobación de plantilla ni entrega.
4. Revisar la barbería y el número emisor mostrados. Escribir **GUARDAR** asocia
   esa configuración al local y reemplaza su archivo anterior. Enter cancela.
5. Se guarda en `%LOCALAPPDATA%\BarberUP\WhatsApp\barberia-ID.bin`, protegido
   mediante DPAPI de Windows con ámbito `CurrentUser` y contexto de barbería.
   No se escribe un archivo de texto plano con el token. Se rechazan rutas
   relativas y carpetas dentro del repositorio; la escritura se reemplaza de
   forma atómica y limpia su archivo temporal.
6. `RevisarWhatsApp.cmd` pide el local, abre su configuración privada con el mismo
   usuario de Windows y repite únicamente la consulta de lectura. Los errores
   muestran el estado HTTP y un código de Meta si está disponible, sin el cuerpo
   privado del proveedor.

Estas herramientas guardan siempre los **envíos desactivados**. No tienen una
opción para activarlos y no se invocan automáticamente al reservar. No se ejecutó
la configuración con credenciales reales durante el desarrollo de esta etapa.
El archivo protegido es local a ese usuario de Windows: no copiarlo al hosting.
El token temporal de las pruebas sigue pudiendo expirar; guardar el archivo no
extiende su vigencia.

## Configuración del emisor para la integración del servidor

`ConfiguracionRecordatoriosWhatsApp` es inmutable y carga exclusivamente las
variables del **proceso** con el prefijo de la barbería pedida. Por ejemplo,
para el local 1:

| Variable | Dato que se configurará en privado |
| --- | --- |
| `BARBERUP_WHATSAPP_1_PHONE_NUMBER_ID` | ID del emisor de ese local |
| `BARBERUP_WHATSAPP_1_TOKEN` | Token con acceso a sus activos |
| `BARBERUP_WHATSAPP_1_API_VERSION` | Versión vigente elegida para la integración |
| `BARBERUP_WHATSAPP_1_TEMPLATE` | Nombre exacto de su plantilla de seis variables |
| `BARBERUP_WHATSAPP_1_LANGUAGE` | Código del idioma de esa plantilla |
| `BARBERUP_WHATSAPP_1_ENABLED` | Solo `true` habilita explícitamente el adaptador |

No hay fallback a un token global ni a la configuración de otra barbería. El
adaptador `EnviadorRecordatorioMeta` exige local coincidente y configuración
habilitada antes de poder crear un emisor; usa una copia privada de los datos
del transporte y devuelve el ID de aceptación. La configuración nunca serializa
el token por defecto. No hay un comando de procesador real agregado en esta etapa.

Antes de habilitar ese adaptador hay que completar el destino autorizado,
aprobar y comprobar la plantilla, configurar activos y credenciales del local,
integrar estados/conciliación y preparar el proceso en el servidor. La vinculación
del ID local al activo de Meta requiere revisión del operador; una consulta
exitosa no acredita por sí sola que un negocio sea dueño del activo.

Para activos propios Meta indica tokens de System User; para barberías cliente
de un Tech Provider, tokens Business Integration System User por cliente mediante
Embedded Signup. La herramienta local no implementa ese onboarding ni amplía permisos.

Referencias oficiales:
[consulta de un número emisor](https://developers.facebook.com/documentation/business-messaging/whatsapp/business-phone-numbers/phone-numbers#get-a-single-phone-number),
[tipos y manejo de tokens](https://developers.facebook.com/documentation/business-messaging/whatsapp/access-tokens).

## Prueba manual de un mensaje

Herramienta local para llamar una vez al `EnviadorWhatsApp` construido en
`Notificaciones`. No modifica el hosting, no consulta la base de datos y no
procesa turnos ni clientes. El ID de barbería es un dato de una prueba manual
confiada al operador; no representa la autorización de una sesión web.

## Preparación

Desde la raíz del repositorio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Herramientas\WhatsApp\PruebaWhatsApp.csproj /restore /t:Build /p:Configuration=Release /v:minimal /nologo
```

Para ensayar la consola con datos ficticios, sin conexión a Meta:

```powershell
& '.\Herramientas\WhatsApp\bin\Release\net48\BarberUP.WhatsApp.Prueba.exe' --simular
```

## Prueba real manual

1. En el panel de la app de Meta, abrir **Paso 1. Pruébalo** y comprobar que el
   teléfono propio esté agregado como destinatario de prueba.
2. Copiar el **Phone Number ID del número emisor de prueba**, distinto del
   número visible, del identificador de la app y de la cuenta de mensajes.
   Copiar también la versión que figure en la URL del ejemplo del panel.
3. Generar un token de acceso temporal vigente. Se ingresa únicamente en la
   consola privada, sin pegarlo en el chat ni en archivos del repositorio.
4. Desde el Explorador de archivos de Windows, abrir `ProbarWhatsApp.cmd` con
   doble clic. Abrirlo desde el editor de código muestra su contenido, no lo
   ejecuta.
5. Ingresar el ID local de la barbería (por defecto, 1), el Phone Number ID,
   la versión de API y el teléfono propio con código de país. Se admite el
   signo `+`, espacios, paréntesis y guiones; se muestran los dígitos finales
   en el resumen para comprobar el destinatario. Para el emisor de prueba,
   usar exactamente los dígitos del destinatario autorizado en Meta, sin
   agregar prefijos que no aparezcan allí. Si el código es `131030`, revisar
   la lista de destinatarios y esa coincidencia antes de repetir el envío.
6. Ingresar el nombre exacto e idioma de una plantilla con variables de texto
   **posicionales en el cuerpo**. Los valores sugeridos corresponden al
   ejemplo `jaspers_market_order_confirmation_v1` / `en_US`, con tres textos.
   Confirmar nombre, idioma y variables con el panel de Meta antes de usarlo.
   El rango de 1 a 20 variables es una decisión de esta consola de prueba,
   no una declaración de un límite de la API. Las plantillas sin variables,
   con parámetros nombrados, multimedia o botones quedan fuera de este ensayo.
7. Pegar el token en el aviso privado. Los caracteres no se muestran y Escape
   cancela. El lector permite tokens de longitud variable, sin el límite de
   256 caracteres de otros lectores antiguos. No se guarda en archivos,
   variables de entorno, argumentos de proceso ni registros de la herramienta.
8. Revisar destinatario, emisor, plantilla, idioma y valores. Escribir
   **ENVIAR** confirma una sola solicitud. Enter o cualquier otra respuesta
   cancela antes de construir la conexión HTTP.

La configuración y el token se mantienen en memoria durante la ejecución.
Para otro intento se vuelven a ingresar. No existe un modo que reciba el token
por argumento de línea de comandos o por entrada redirigida del proceso real.

## Resultado

La herramienta usa HTTPS contra `graph.facebook.com`, sin redirecciones
automáticas y con tiempo de espera de 30 segundos. No registra cabeceras,
tokens ni respuestas completas. En un rechazo HTTP muestra solamente el
estado HTTP y, si existe, el código numérico de error de Meta.

Un identificador de mensaje en una respuesta exitosa indica aceptación de la
solicitud. La entrega se comprueba en el WhatsApp receptor y mediante los
estados posteriores de Meta. Si hay un tiempo de espera o no puede comprobarse
la respuesta, revisar el resultado antes de repetir: no hay reenvíos automáticos.

El 19/12/2026 se compiló la herramienta en Release y se ejecutó su modo
`--simular`. También pasaron las 38 comprobaciones del ejecutor de
`Pruebas/WhatsAppSimulado`, incluida la confirmación y la cancelación de la
consola. Posteriormente, el mismo día, la operadora completó la prueba real
desde esta consola: Meta aceptó la solicitud de la plantilla de demostración
y la usuaria confirmó que recibió el mensaje en su propio WhatsApp. Un intento
anterior devolvió `131030`; el envío funcionó al usar el destinatario exactamente
como estaba autorizado en el panel de Meta. No se guardaron el token ni el
teléfono personal en esta documentación.

El siguiente paso está documentado en [PLANTILLA_RecordatorioTurno.md](PLANTILLA_RecordatorioTurno.md):
la plantilla de recordatorio ya fue enviada a revisión en Meta, todavía sin
aprobación ni envío real. Su clase `PlantillaRecordatorioWhatsApp` prepara las
seis variables; tras agregarla, las pruebas simuladas pasaron 45 comprobaciones.

La autorización del cliente ya tiene su pantalla propia y la programación de
24 horas tiene una cola independiente por barbería, probada con transportes
simulados. La migración 13 se aplicó localmente sin crear avisos ni iniciar un
procesador. El envío real de recordatorios sigue pendiente: requiere verificar
el destino, preparar el emisor y sus credenciales por local, comprobar la plantilla
aprobada e integrar estados de Meta y ejecución en el hosting. Esta consola
continúa siendo únicamente la prueba manual de un mensaje.
