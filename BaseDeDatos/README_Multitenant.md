# Aislamiento por barbería: estado local

Actualizado el 15 de diciembre de 2026. Estos cambios están en desarrollo local.
La conversión multitenant todavía no está lista para publicarse con varios locales.

## Alta de clientes

- Recepción y Administración toman `BarberiaId` de la sesión autenticada.
- El registro público es anónimo y exige `/b/{slug}/registro`.
  El servidor consulta ese slug y obtiene el identificador de una barbería activa.
  El enlace identifica un destino público; no concede permisos sobre fichas existentes.
- El acceso directo a `RegistrateForm.aspx`, los enlaces desconocidos y los locales
  inactivos no habilitan el registro. No se utiliza una barbería por defecto.
- Ningún campo del formulario ni parámetro `BarberiaId` selecciona el propietario.
- La ficha y la cuenta se crean en una transacción. Se verifica la barbería activa
  dentro de esa operación. El registro crea siempre un usuario Cliente.
- `ViewStateUserKey` depende de la sesión y la barbería para no reutilizar el estado
  de un formulario entre locales. Los mensajes de registro no informan que una cuenta
  existe en otra barbería.
- La carga de la cuenta WebForms exige que la ficha y el usuario tengan la misma
  barbería y que esta esté activa. TotalManager conserva su condición global.

## Esquema local

Los scripts siguientes verifican `DB_NAME()` y deben ejecutarse sobre `BarberiaDB`
local. No están preparados para ejecutarse directamente sobre el hosting.

| Archivo | Protección |
| --- | --- |
| `07_Local_TurnosPorBarberia.sql` | Barbería obligatoria en turnos y claves compuestas con cliente, barbero y servicio. |
| `08_Local_CuentasYClientesPorBarberia.sql` | Barbería obligatoria en fichas, perfiles coherentes y clave compuesta entre cuenta y ficha. |
| `09_Local_EnlacesDeRegistro.sql` | Slug público con formato válido y unicidad por local. |
| `10_Local_RecuperacionContrasenas.sql` | Versión de credenciales, recuperación de uso único, límites de solicitud y cola de correo. |
| `11_Local_RecordatoriosTurnos.sql` | Agenda en UTC y cola de recordatorios con relaciones compuestas por barbería. |
| `15_Local_ControlIntentosIngreso.sql` | Contadores temporales de ingreso compartidos por Web y API, sin guardar credenciales ni cambiar usuarios. |

Los scripts conservan datos existentes y se pueden repetir. Si detectan relaciones
incoherentes, abortan el cambio. El esquema previo de barberías y asignación de
`BarberiaId` se preparó manualmente; falta versionar esos pasos antes de preparar
una migración completa del hosting.

Los enlaces locales de BarberUP son `/b/barberup` y `/b/barberup/registro`.
Estos cambios no se desplegaron en producción.

El límite de ingreso cuenta 10 intentos por correo en 15 minutos y 100 por origen en 5 minutos. Es persistente en SQL y no se reinicia al cambiar de sesión, enlace o proceso. La migración 15 debe aplicarse antes de desplegar el código que la requiere; ver [Seguridad](../Herramientas/Seguridad/README.md#límite-de-intentos-de-ingreso).

## Inicio, catálogo, cuenta y navegación web

- Inicio, Servicios, Ingresar, Reservar, Mi cuenta y Registro exitoso tienen rutas
  bajo `/b/{slug}`. El menú y las selecciones conservan ese destino.
- Las páginas públicas muestran únicamente servicios y barberos activos del local
  del enlace. Una visita anónima a las rutas antiguas de Inicio o Servicios lleva
  al ingreso general; nunca obtiene el primer local de la base por defecto.
- Una cuenta local no puede utilizar las pantallas de otro slug. Las rutas antiguas
  autenticadas obtienen el local de la cuenta, sin aceptar `BarberiaId` de la URL.
- `PaginaBarberia` centraliza la resolución del local, la comprobación de la sesión,
  el token de formulario por cuenta/local y respuestas sin caché. También se aplica
  a las páginas del personal. Las sesiones anteriores al cambio deben ingresar de
  nuevo porque ahora incluyen `UsuarioId`.
- `SesionBarberia` vuelve a consultar cuenta, perfil, ficha y local activo en SQL
  en cada petición. El método AJAX de búsqueda de clientes utiliza la misma
  comprobación, ya que no ejecuta el ciclo de vida de una página WebForms.
- El historial exige cliente y barbería en SQL y verifica las relaciones del turno.
  La disponibilidad exige un barbero activo del local. Se quitaron las consultas
  generales de clientes, servicios y barberos que ya no tenían consumidores.
- La selección previa del servicio se vincula a su barbería y se conserva al
  ingresar en esa cuenta. Una cuenta de otro local no reutiliza esa selección.

Verificación de este bloque: 63 comprobaciones HTTP correctas contra IIS Express
y SQL Server reales, con cuentas creadas por el registro público y dos reservas
confirmadas mediante los formularios. Cuatro comprobaciones adicionales en Datos
validaron el historial propio, el rechazo del historial ajeno y la ausencia de
horarios para un barbero ajeno o inactivo. El resultado está en
`Pruebas/RegistroHttp/resultado-web-2026-12-14.json`; incluye los recuentos de SQL
sin claves, cookies ni tokens.

## Verificación realizada

- Compilación de Web, Datos y Dominio correcta.
- Esquema 08 y 09 aplicado dos veces sobre una base temporal sin cuentas: válido
  e idempotente. La relación SQL cuenta-ficha verifica ambas columnas y está activa.
- 14 casos de consulta de slugs: local correcto, desconocido, inactivo y formatos
  inválidos, incluyendo una entrada de inyección SQL.
- Ocho validaciones de alta rechazadas antes de escribir: contexto inválido,
  propietario incompatible, ficha existente, hash inválido y correo inválido.
- Tras aplicar las migraciones locales se conservaron 12 fichas, seis cuentas
  y nueve turnos; no hay cuentas vinculadas con fichas ajenas.

En un primer intento, la revisión automática bloqueó un comando que creaba
cuentas de ejemplo y otro de precompilación adicional. Esos comandos no se
ejecutaron ni se cambiaron políticas para ejecutarlos.

La verificación posterior utilizó el formulario público normal por HTTP sobre
una base temporal sin cuentas precargadas. `Pruebas/RegistroHttp` contiene el
ejecutable, su esquema y el resultado del 14 de diciembre de 2026:

- 20 comprobaciones HTTP correctas: altas en dos locales, login, validaciones,
  formularios cruzados, campos de propietario manipulados, correos duplicados,
  envíos simultáneos y rechazo de accesos de Cliente a pantallas del personal.
- Verificación posterior en SQL: tres cuentas y tres fichas, con perfil Cliente
  y barbería correctos; cero fichas huérfanas o relaciones entre locales distintos.
  Las contraseñas quedaron almacenadas como hashes PBKDF2.
- El entorno temporal se eliminó y la base local habitual conservó sus datos.

La prueba encontró un error MAC al enviar el formulario: una sesión anónima vacía
podía cambiar su identificador entre GET y POST. Se corrigió persistiendo un token
en la sesión y combinándolo con el slug para `ViewStateUserKey`, sin desactivar
la validación MAC.

El alta exitosa por HTTP desde Recepción quedó verificada después en
`Pruebas/TotalManagerHttp`; el recorrido equivalente de Administración no se
probó por separado.
Estas pruebas del registro público no certifican ausencia total de fugas ni
completan los pendientes de otras superficies indicados abajo.

## API de servicios

- El token incluye `barberia_id` obtenido de la cuenta en SQL. Las lecturas del
  catálogo ahora requieren autenticación, igual que las modificaciones.
- La autorización vuelve a comprobar la cuenta, ficha activa, local y rol en cada
  petición. Rechaza claims ausentes, duplicados o incompatibles y permisos antiguos
  tras un cambio de rol, local o estado.
- `ContextoBarberia` es una dependencia por petición y solo se establece después
  de autorizar. SQL exige ese contexto en todas las operaciones y filtra también
  el estado activo del local. Los campos JSON, headers y parámetros no sustituyen
  al propietario. Los IDs ajenos responden `404` y las respuestas no se cachean.
- TotalManager no recibe un local por defecto ni acceso implícito a sus catálogos.
  Su futura gestión global requiere operaciones y una política explícitas.
- La política por defecto y de respaldo exige el contexto de local. El login y
  la documentación de desarrollo son las excepciones anónimas explícitas.

Verificación: 107 pruebas habituales correctas y una prueba explícita con SQL
real para CRUD de servicios. Esta última usa cuentas de autorización en memoria
y crea y elimina su propia base; no modifica cuentas reales.

Además, 29 comprobaciones HTTP del recorrido web y API pasaron contra servidores
reales: cuentas Cliente creadas mediante formularios, login de la API contra SQL,
tokens reales y catálogo de dos locales. `Pruebas/RegistroHttp/resultado-api-2026-12-14.json`
registra el resultado, sin claves ni tokens. La comprobación SQL posterior conservó
tres cuentas, tres fichas y ambos catálogos, sin relaciones ajenas. Se eliminaron
las bases de prueba y se detuvieron sus servidores.

## Fotos y archivos

- Las fotos del equipo son contenido público del catálogo. Su edición exige
  Administración del local y una fila de barbero consultada por ID y barbería.
- Se quitó `hfFotoActual`: el formulario no puede elegir la ruta que se conserva.
  La foto anterior proviene de la fila propia en SQL. La capa Datos rechaza nuevas
  rutas de otra barbería y la sustitución por una foto anterior de otra fila.
- Las nuevas cargas se guardan bajo `Imagenes/Barberos/{BarberiaId}/{GUID}.jpg`.
  El nombre original no determina el destino. Se decodifica el JPG/PNG completo,
  se limita tamaño y dimensiones, se aplica orientación y se genera un JPG de
  hasta 1600 píxeles de lado, sin EXIF ni otros metadatos del archivo de entrada.
- Un archivo nuevo no confirmado se elimina al salir de la operación. Se comprueban
  duplicados y pertenencia del barbero antes de crear el archivo. Las fotos anteriores
  no se borran automáticamente, para conservar referencias existentes.
- Inicio, Mi cuenta y Gestión comparten la validación de rutas antes de mapearlas.
  No aceptan URLs externas, traversal ni carpetas de fotos de otro local.
- Las fotos antiguas siguen siendo públicas y mantienen compatibilidad con sus
  rutas anteriores. No se movieron ni modificaron esos archivos automáticamente.
- Las carpetas de cargas están fuera de Git. En el despliegue deben conservarse
  y respaldarse junto con la base: no activar la eliminación de archivos existentes
  ni sobrescribirlas con una copia anterior. Las cargas nuevas no se incluyen
  automáticamente en la publicación de código.

Verificación: compilación correcta; 43 pruebas de archivos y SQL reales mediante
`Pruebas/FotosBarberos`; siete comprobaciones HTTP locales del inicio, imagen pública,
bloqueo de configuración, DLL, código, proyecto y listado de fotos. La base y carpeta
temporales se eliminaron. La carga multipart con una cuenta de Administración creada
por el panel quedó verificada después en `Pruebas/TotalManagerHttp`, junto con la
edición sin cargar otra foto y el rechazo de un ID de barbero ajeno.

## TotalManager

- El login reconoce el perfil global y dirige a `TotalManager.aspx`. Su página base
  exige una cuenta global vigente en SQL, sin barbería ni ficha. Tiene un token de
  formulario por sesión/cuenta y respuestas sin caché.
- Solo la herramienta del operador crea el primer TotalManager, una vez y con hash.
  No hay inicialización web pública, credenciales por defecto ni promoción de cuentas
  existentes. El acceso real de la dueña ya se configuró localmente mediante la
  herramienta del operador; no se registró su contraseña en archivos.
- El panel lista locales, crea el local con Administración y Recepción opcional, y
  permite pausarlo o reactivarlo. No borra sus datos ni permite usar un correo ocupado.
- «Ver datos y cuentas del local» muestra los correos del equipo y los recuentos de
  clientes, barberos, servicios y turnos. La consulta global exige TotalManager y
  mantiene la agrupación por barbería. El modelo no contiene hashes ni contraseñas.
- El formulario convierte el enlace a minúsculas y enfoca los avisos después de una
  validación para que el alta no parezca exitosa cuando todavía falta corregirla.
- `GestionBarberiasDatos` vuelve a exigir el perfil global dentro de cada transacción.
  El alta de local y personal es atómica; SQL asigna el mismo ID de local y perfiles
  fijos. TotalManager no obtiene acceso implícito al trabajo de una barbería.
- La pausa deja sin acceso a las sesiones locales y oculta el enlace público. La
  reactivación permite iniciar sesión otra vez. Otros locales conservan su acceso.

43 comprobaciones reales de herramienta, SQL y HTTP en `Pruebas/TotalManagerHttp`
verificaron el recorrido completo, pausas, perfiles, formularios cruzados, revocación
y rollback al fallar la segunda cuenta. También completaron la carga multipart de
fotos y el alta de clientes desde Recepción. Se eliminaron los recursos de prueba.
El panel está local y no se desplegó. La inspección visual de navegador está pendiente:
la revisión automática bloqueó la captura con Chrome sin indicar un motivo específico.

## Pendientes antes de habilitar varios locales

### Identidad, contactos y horarios por local

Implementado localmente: Administración tiene «Mi barbería» y TotalManager tiene
«Configurar barbería» en cada local. Comparten un formulario con nombre, teléfono
de contacto, WhatsApp de contacto, Instagram y días/horas de atención. El WhatsApp
de contacto es un enlace de conversación; no cambia credenciales ni emisores de Meta.

La migración `14_Local_ConfiguracionBarberias.sql` crea una tabla por BarberiaId,
sin copiar contactos de demostración. Se aplicó dos veces en la base local y empezó
vacía. Los locales sin configuración mantienen la agenda inicial de martes a sábado
de 09:00 a 21:00 y no publican contactos inventados.

Datos revalida actor, versión de credenciales y perfil en una transacción. El
administrador solo puede consultar/editar su local activo; TotalManager puede
asistir a cualquier local, incluso pausado. Esta edición no permite cambiar el
slug, estado, personal ni identidad del local. Los formularios vinculan su token
a cuenta y barbería y no admiten elegir al actor desde parámetros de la petición.

El inicio muestra el nombre del local como título principal. La cabecera, pie,
contacto para cambios de turno y Mi cuenta usan sus datos. Cada enlace público
resuelve su propia configuración y se ocultan los contactos no cargados.

El horario es un intervalo del mismo día para los días seleccionados, en pasos de
media hora y con la zona de Argentina que ya usa la aplicación. La disponibilidad,
reserva y reprogramación lo consultan por local; las escrituras vuelven a validar
el horario en su transacción. Cambiarlo no cancela reservas ya confirmadas.

Validación: compilación Web correcta y 81 comprobaciones SQL/HTTP en
`Pruebas/TotalManagerHttp`. No se cambiaron datos públicos de locales reales para
el ensayo. Antes de desplegar el código hay que aplicar la migración 14 en el
hosting junto con las migraciones locales anteriores; el hosting sigue sin cambios.

### Preferencias de WhatsApp del cliente

El 19/12/2026 se agregó `/b/{slug}/avisos`, con acceso desde Mi cuenta. La
pantalla permite autorizar recordatorios del propio local y retirar la autorización.
El número se guarda separado del contacto general; retirarla elimina ese destino
sin modificar el correo, las reservas ni las preferencias de otros clientes.

`12_Local_PreferenciasWhatsApp.sql` prepara una tabla nueva con claves compuestas
por barbería/ficha y barbería/cuenta. No habilita a clientes existentes. La capa
Datos deriva la ficha de la cuenta autenticada y revalida perfil Cliente, local,
ficha activa y versión de credenciales dentro de la transacción. El formulario
tiene token por sesión, cuenta y local, además de ViewStateUserKey y respuestas
sin caché. No admite elegir al titular mediante campos o parámetros de URL.

Se conservan fecha UTC y versión del texto de autorización. El registro no
acredita posesión del teléfono; esa verificación, el transporte real,
las credenciales por emisor, los estados de entrega y el despliegue siguen
pendientes. Los recordatorios por mail mantienen su funcionamiento separado.
Las pruebas están en `Pruebas/PreferenciasWhatsApp`.

Verificación del 19/12/2026: compilación de Web correcta y 44 comprobaciones
SQL/HTTP correctas, con dos clientes de A y uno de B. Se eliminaron la base
y el IIS temporales, sin mensajes reales. La migración 12 se aplicó en
`BarberiaDB` local y la tabla comenzó vacía. No se aplicó en el hosting.

### Integración y despliegue

La cola de WhatsApp y su procesador por barbería se verificaron el 19/12/2026
con 47 comprobaciones SQL/HTTP simulado. El script 13 se aplicó localmente con
la cola vacía y sin iniciar un proceso. Los mensajes con resultado incierto no
se reenvían automáticamente. La aceptación del proveedor no se confunde con
entrega al teléfono. La cola sigue sin un transporte real conectado ni programador activo.

El 20/12/2026 la plantilla propia `barberup_recordatorio_turno_v1` ya figuraba
activa en Meta. La dueña completó una prueba manual desde C# con seis datos
ficticios y confirmó que recibió el mensaje en su WhatsApp. Ese ensayo no consultó
reservas ni procesó la cola SQL; no acredita el envío automático de 24 horas,
el alta de emisores de otros locales ni estados de entrega por webhook.

La recuperación local se verificó el 15/12/2026 con 43 comprobaciones HTTP/SQL en
`Pruebas/RecuperacionHttp`, 43 regresiones de TotalManager y 114 pruebas habituales
de la API. La dueña completó la configuración privada del SMTP local y confirmó
la recepción real del enlace, el cambio de contraseña y el nuevo ingreso.
Los recordatorios están implementados localmente y cuentan con 42 comprobaciones
SQL de aislamiento, fechas, cancelación, reprogramación, concurrencia y reintentos.
Falta la prueba manual de un recordatorio por correo y preparar los procesadores
en producción. WhatsApp tiene una entrega manual confirmada desde la consola;
su recorrido automático desde una reserva todavía está pendiente.

- Completar los recorridos restantes del personal (por ejemplo, el alta de clientes
  desde Administración) y revisar cachés, sesiones, exportaciones y mensajes de error
  como superficies de aislamiento.
- El correo de acceso sigue siendo globalmente único. Hay que definir y probar
  el modelo de identidad para clientes de varios locales antes de cambiar esa
  restricción; cambiarla sola volvería ambiguo el login actual de la API.
- Completar la gestión posterior de empleados y revisar visualmente el panel TotalManager.
- Llevar la recuperación local verificada y los recordatorios al hosting
  conforme a `PLAN_Correos.md`, con configuración privada y verificación del
  programador del hosting. El cambio de contraseña invalida
  sesiones Web y JWT anteriores mediante `VersionCredenciales`.
- Mantener pruebas reproducibles de aislamiento, ejecutar pruebas HTTP con
  identidades de al menos dos barberías y preparar una migración completa y
  verificada antes del despliegue.
