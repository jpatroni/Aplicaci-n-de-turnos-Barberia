# API de la barbería

API ASP.NET Core sobre .NET 10. Usa la base SQL Server `BarberiaDB` del proyecto.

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

## Probar desde Postman

1. Enviar `POST https://localhost:7144/api/autenticacion/login` con **Body → raw → JSON**:

```json
{
  "email": "correo-de-una-cuenta-existente",
  "contrasena": "su-contraseña"
}
```

2. Un ingreso correcto devuelve `200` con `id`, `email`, `perfil` y `token`. Las credenciales incorrectas devuelven `401` con un mensaje común. Nunca se devuelve el hash ni la clave de firma.
3. Copiar solamente el valor de `token`.
4. En la solicitud a proteger, elegir **Authorization → Bearer Token** y pegarlo en **Token**. Postman enviará `Authorization: Bearer <token>`.

| Solicitud | Acceso | Resultado correcto |
| --- | --- | --- |
| `GET /api/servicios` | Público | `200` |
| `GET /api/servicios/{id}` | Público | `200` o `404` |
| `POST /api/servicios` | Administrador | `201` |
| `PUT /api/servicios/{id}` | Administrador | `204` o `404` |
| `DELETE /api/servicios/{id}` | Administrador | `204` o `404` |

Sin token, o con uno inválido o vencido, las modificaciones responden `401`. Con un token válido de Cliente o Recepcionista, responden `403`. Los datos inválidos de un administrador siguen respondiendo `400`. La baja conserva el registro con `Activo = 0`.

Los roles se obtienen del perfil guardado en SQL: Cliente = 1, Administrador = 2, Recepcionista = 3. El login no acepta un rol enviado por el cliente.

La validación comprueba firma HMAC-SHA256, emisor, audiencia y vencimiento, sin margen adicional de tiempo. La firma protege la integridad del token, pero no cifra su contenido. El token conserva sus permisos hasta vencer; este ejemplo no incorpora renovación ni revocación de tokens.

## Recorrido del código

- `AutenticacionController`: recibe las credenciales y devuelve una respuesta con el token.
- `ServicioAutenticacion`: busca la cuenta y solicita verificar su contraseña.
- `ConsultaUsuariosSql`: consulta las cuentas existentes en SQL Server.
- `VerificadorContrasenas`: verifica el formato PBKDF2 que ya utiliza la web.
- `GeneradorTokens`: construye los claims, el vencimiento y la firma.
- `ConfiguracionSeguridad`: registra las dependencias y configura la validación JWT.
- `ServiciosController`: exige el rol Administrador en las operaciones de modificación.

## Pruebas automatizadas

Desde la carpeta de la solución:

```powershell
dotnet run --project Barberia.Api.Tests
```

Las pruebas de integración usan la autenticación JWT y los controladores reales, con cuentas y catálogo simulados en memoria. No requieren la clave local ni modifican SQL Server. Comprueban los roles, firmas inválidas, tokens vencidos, emisor y audiencia incorrectos, configuración incompleta y los resultados HTTP. La verificación de cuentas reales en SQL se puede completar desde Postman con las cuentas del proyecto.
