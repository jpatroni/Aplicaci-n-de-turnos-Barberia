# API de la barbería

API ASP.NET Core sobre .NET 10. Usa la base SQL Server `BarberiaDB` del proyecto.

El login comparte con la Web el [control persistente de intentos](../Herramientas/Seguridad/README.md#límite-de-intentos-de-ingreso): 10 por correo/15 minutos y 100 por origen/5 minutos. Responde 429 y `Retry-After` al agotar el cupo, y 503 si no puede aplicar el control SQL. Requiere la migración 15 antes de desplegar. Nunca se toma la dirección de origen desde un campo del formulario o un encabezado arbitrario del cliente.

## Para qué se documenta

La documentación es el contrato de uso de la API: explica qué dirección llamar, qué datos enviar, qué permisos hacen falta y cómo interpretar las respuestas. Ayuda a quien construya una pantalla web o móvil, a los compañeros que mantengan el código y a quienes revisen el proyecto en el portafolio.

OpenAPI es el documento técnico en JSON que describe ese contrato. Swagger UI lo lee y construye una pantalla para explorar y probar las operaciones. Las descripciones y los esquemas se generan a partir del código y se completan con metadatos; las pruebas comprueban que coincidan con las respuestas reales.

## Configuración local

1. Tener instalado el SDK de .NET 10 y preparar SQL Server con los scripts de `BaseDeDatos`.
2. Revisar `ConnectionStrings:BarberiaDB` en `appsettings.Development.json`.
3. Crear la clave de firma en Secretos de usuario. El proyecto ya incluye `UserSecretsId`.

En PowerShell, desde la carpeta de la solución:

```powershell
$bytes = New-Object byte[] 32
$generador = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$generador.GetBytes($bytes)
$generador.Dispose()
$clave = [Convert]::ToBase64String($bytes)
@{ 'Jwt:SigningKey' = $clave } | ConvertTo-Json | dotnet user-secrets set --project Barberia.Api/Barberia.Api.csproj
```

La clave queda en el perfil local del desarrollador, fuera del repositorio. No se debe copiar al código ni a los archivos `appsettings`. Cada desarrollador necesita preparar su secreto. Secretos de usuario es una herramienta para desarrollo local y no cifra el archivo en disco.

El bloque `Jwt` define `Issuer`, `Audience` y `ExpirationMinutes`. El valor actual es de 30 minutos. La aplicación comprueba al arrancar que la configuración esté completa y que la clave tenga formato Base64 con al menos 32 bytes. En otros entornos, estos mismos valores deben proporcionarse mediante la configuración del servidor o un gestor de secretos.

Para ejecutar:

```powershell
dotnet run --project Barberia.Api --launch-profile https
```

## Documentación interactiva y Swagger

Con la API ejecutándose en desarrollo:

- Pantalla: `https://localhost:7144/swagger`.
- Documento OpenAPI: `https://localhost:7144/openapi/v1.json`.

La pantalla muestra las seis operaciones del catálogo y del login. El ejemplo `WeatherForecast` de la plantilla queda fuera de la documentación de la barbería.

Todas las operaciones de `/api/servicios`, incluidas las consultas GET, requieren
un token de una cuenta activa de la barbería. El catálogo público por enlace será
una operación separada; estas direcciones no devuelven un catálogo global.

Para usar un token:

1. Desplegar **POST /api/autenticacion/login** y elegir **Try it out**.
2. Reemplazar el correo y la contraseña del ejemplo por los de una cuenta existente. El ejemplo no contiene credenciales reales.
3. Pulsar **Execute**. Si las credenciales son correctas, copiar solamente el valor de `token`, sin comillas.
4. Pulsar **Authorize**, pegar el token sin escribir `Bearer` y confirmar con **Authorize**. La herramienta agrega el prefijo al enviar la solicitud.
5. Cerrar el cuadro y probar una operación. GET devuelve solo servicios activos de la barbería de esa cuenta. Las modificaciones exigen Administrador de ese mismo local.
6. Si vence el token, iniciar sesión nuevamente. Para probar sin token, usar **Authorize → Logout**.

Una prueba de permisos que no cambia datos consiste en consultar primero un ID inexistente con GET y luego enviar PUT con ese mismo ID y datos válidos. Sin token responde `401`; con un token de Cliente o Recepcionista, `403`; con uno de Administrador, `404`, porque el acceso pasó pero el servicio no existe. Un PUT válido sobre un ID existente sí modifica el servicio, y DELETE lo marca inactivo.

Las operaciones muestran sus formatos de entrada, ejemplos y respuestas. Se distinguen los errores `400` de validación, `401` de autenticación, `403` de permisos, `404` de recurso ausente, `415` cuando el cuerpo no se envía como JSON y `500` para errores internos. PUT documenta tanto el mensaje de ID inválido como el objeto de validación del cuerpo. La creación publica la cabecera `Location`, donde se puede consultar el ID recién generado.

Swagger y el documento se publican solamente en el entorno Development. Los atributos de documentación no reemplazan la validación ni la autorización: `[Authorize]` y la configuración JWT siguen controlando los permisos en el servidor.

## Probar desde Postman

1. Enviar `POST https://localhost:7144/api/autenticacion/login` con **Body → raw → JSON**:

```json
{
  "email": "correo-de-una-cuenta-existente",
  "contrasena": "su-contraseña"
}
```

2. Un ingreso correcto devuelve `200` con `id`, `email`, `perfil`, `barberiaId` y `token`. Las credenciales incorrectas devuelven `401` con un mensaje común. Nunca se devuelve el hash ni la clave de firma.
3. Copiar solamente el valor de `token`.
4. En la solicitud a proteger, elegir **Authorization → Bearer Token** y pegarlo en **Token**. Postman enviará `Authorization: Bearer <token>`.

| Solicitud | Acceso | Resultado correcto |
| --- | --- | --- |
| `GET /api/servicios` | Cuenta activa del local | `200` con su catálogo |
| `GET /api/servicios/{id}` | Cuenta activa del local | `200` o `404` |
| `POST /api/autenticacion/login` | Público | `200` con el token, o `401` |
| `POST /api/servicios` | Administrador | `201` |
| `PUT /api/servicios/{id}` | Administrador | `204` o `404` |
| `DELETE /api/servicios/{id}` | Administrador | `204` o `404` |

Sin token, o con uno inválido o vencido, las operaciones del catálogo responden
`401`. Un token firmado sin contexto válido responde `403`. Cliente y Recepcionista
pueden consultar su catálogo, pero sus modificaciones responden `403`. Un ID de
otro local responde el mismo `404` que uno inexistente. La baja conserva el registro
con `Activo = 0`. Los datos inválidos de un administrador autorizado responden `400`.

Los roles y la barbería se obtienen de SQL: Cliente = 1, Administrador = 2,
Recepcionista = 3 y TotalManager = 4. El login no utiliza roles ni propietarios
enviados por el cliente. TotalManager conserva `barberiaId = null`; su token no
concede acceso implícito a los catálogos locales. Su gestión global tendrá una
política y operaciones explícitas propias.

La validación comprueba firma HMAC-SHA256, emisor, audiencia y vencimiento, sin
margen adicional de tiempo. La firma protege la integridad del token, pero no cifra
su contenido. Los tokens locales incluyen `sub`, rol y `barberia_id`. En cada petición,
la autorización vuelve a consultar la cuenta y verifica que el local y su ficha
sigan activos, y que usuario, rol y barbería coincidan con el token. Un cambio de
rol o local invalida sus permisos anteriores. No se incorpora renovación ni una
lista de revocación de tokens individuales.

El correo de acceso sigue siendo globalmente único. No se cambió esa restricción:
se necesita un diseño de identidad y membresías antes de admitir el mismo correo
en varios locales.

## Recorrido del código

- `AutenticacionController`: recibe las credenciales y devuelve una respuesta con el token.
- `ServicioAutenticacion`: busca la cuenta y solicita verificar su contraseña.
- `IConsultaUsuarios` y `ConsultaUsuariosSql`: consultan la cuenta y comprueban la relación entre ficha, usuario y barbería activa.
- `VerificadorContrasenas`: verifica el formato PBKDF2 que ya utiliza la web.
- `GeneradorTokens`: construye los claims, el vencimiento y la firma.
- `ConfiguracionSeguridad`: registra las dependencias y configura la validación JWT.
- `BarberiaAutorizadaHandler`: exige claims únicos y coherentes y valida la cuenta actual antes de autorizar.
- `ContextoBarberia`: conserva la barbería autorizada en una instancia por petición.
- `ConsultaServiciosSql`: exige ese contexto y agrega el filtro de barbería y local activo a todas sus consultas, altas y modificaciones.
- `ServiciosController`: protege también las lecturas y exige Administrador en las modificaciones. Sus respuestas no se almacenan en caché.

Los encabezados `X-Barberia-Id`, parámetros de URL y campos JSON no seleccionan el
propietario. Sin contexto autorizado, Datos falla antes de abrir la conexión.
La política por defecto y la de respaldo exigen este contexto; solo el login y
la documentación de desarrollo se declaran anónimos. Una operación global futura
necesitará una política explícita diferente.

## Cómo se construyó la documentación

1. Los DTO definen los datos. Por ejemplo, `CrearServicioSolicitud` describe la entrada y `CrearServicioRespuesta` contiene el ID creado.
2. Los atributos de los controladores aportan el título (`EndpointSummary`), la explicación (`EndpointDescription`) y los códigos y tipos de respuesta (`ProducesResponseType`). Cada atributo describe el comportamiento del método; no ejecuta consultas ni modifica datos.
3. `Documentacion/RegistroDocumentacion.cs` conecta las personalizaciones con la generación de OpenAPI. `Program.cs` solo llama a ese registro y publica el documento y la pantalla durante el desarrollo.
4. `DocumentoApiTransformer` prepara el título, la explicación general y la definición de autenticación Bearer. Esa definición habilita el botón Authorize.
5. `OperacionApiTransformer` lee los permisos de cada endpoint para marcar únicamente las operaciones protegidas. También agrega ejemplos, explica los parámetros, documenta Location y los dos formatos del error de PUT.
6. `ReglasEsquemaTransformer` refleja la regla personalizada de precio mayor que cero y los campos obligatorios de las solicitudes de servicios.
7. Swagger UI lee el documento resultante y presenta los formularios. Al pulsar Execute, hace una solicitud HTTP real, igual que Postman.

Estos cambios conservan la separación entre documentación, controladores, servicios y acceso a datos. Si cambia el comportamiento de una operación, hay que actualizar sus metadatos y comprobar el contrato con las pruebas; el generador no puede adivinar por sí solo todos los resultados posibles.

## Pruebas automatizadas

Desde la carpeta de la solución:

```powershell
dotnet run --project Barberia.Api.Tests
```

La ejecución habitual utiliza autenticación, autorización y controladores reales,
con cuentas y catálogo en memoria. La verificación de contraseña se sustituye
solo en este servidor de pruebas. No requiere secretos locales ni escribe en SQL.
Comprueba cruces entre dos locales, manipulación de claims, cambios de rol o
barbería, cuentas desactivadas, peticiones concurrentes y datos de propietario
manipulados, además de la validación JWT existente.

Para ejecutar la prueba explícita con SQL Server local:

```powershell
$env:BARBERUP_SQL_TEST_SERVER = '.\SQLEXPRESS'
dotnet run --project Barberia.Api.Tests -- -explicit only -class Barberia.Api.Tests.AislamientoSqlTests
```

Esa prueba crea y elimina una base `BarberUP_Api_Test_` con nombre aleatorio.
El catálogo y sus escrituras usan `ConsultaServiciosSql` real; las cuentas de
autorización permanecen en memoria. No crea cuentas en SQL ni utiliza BarberiaDB.
Verifica filtros, creación con propietario del servidor, edición, baja y rechazo
de locales desactivados. Requiere permisos para crear una base en esa instancia
de desarrollo. El certificado confiado es solo el de la prueba local.

Las pruebas de `DocumentacionOpenApiTests` también leen OpenAPI, verifican los requisitos Bearer de cada operación, usan los ejemplos publicados y comparan códigos y tipos de contenido con las respuestas HTTP. Comprueban que Swagger cargue en desarrollo, que la documentación no se publique en otros entornos y que no incluya la clave de firma ni los hashes de las cuentas.

La ejecución del 14 de diciembre de 2026 completó 107 pruebas habituales y la prueba
explícita con SQL real. El ejecutable `Pruebas/RegistroHttp`, con una API local como
cuarto argumento, también completó 29 comprobaciones web y API sobre servidores y
SQL reales, sin sustituir sus dependencias: se registraron cuentas Cliente por
formularios y se utilizaron sus contraseñas para el login normal de la API.
El resultado se conserva en `Pruebas/RegistroHttp/resultado-api-2026-12-14.json`.
Ese recorrido no crea administradores: las modificaciones Administrador se verifican
en la prueba SQL explícita con las cuentas de autorización de prueba.
