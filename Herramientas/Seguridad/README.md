# Revisión de seguridad

Antes de crear un commit, ejecutá `RevisarSeguridad.cmd` desde el Explorador de archivos. Requiere PowerShell 7, Git y el SDK .NET 10. La primera ejecución descarga Gitleaks 8.30.1 desde su distribución oficial y verifica los SHA-256 fijados del archivo y del ejecutable antes de ejecutarlo.

También se puede ejecutar desde la raíz del repositorio:

```powershell
pwsh -NoProfile -File Herramientas/Seguridad/RevisarSeguridad.ps1
```

Los filtros opcionales son `-SoloSecretos` y `-SoloDependencias`. Sin filtros ejecuta ambos controles. El código de salida es 0 cuando los controles terminaron sin alertas conocidas, y 1 si hay alertas o una revisión incompleta.

## Qué se comprueba

- NuGet audita las dependencias directas e indirectas de los tres proyectos con PackageReference: API, pruebas de API y Notificaciones. `Directory.Build.props` convierte las alertas NU1900–NU1905 en errores, incluidos los fallos de consulta. Requiere acceso a las fuentes de paquetes y sus datos de auditoría.
- Gitleaks revisa los archivos actuales y todo el historial accesible mediante las referencias Git locales (`--all`). En la copia de trabajo omite `.git`, `.vs`, `bin`, `obj` y `packages`. En el historial no omite esas carpetas. No descarga ramas remotas por su cuenta.
- Usa las reglas oficiales de Gitleaks y una regla adicional para tokens de Meta. Los valores se redactan al 100%; la consola solo presenta ruta, línea, regla y commit. Los informes se guardan fuera del repositorio, en `%LOCALAPPDATA%\BarberUP\Revisiones\<identificador>`.

El workflow `.github/workflows/seguridad.yml` ejecutará estos controles en cada push y pull request cuando se suban estos archivos a GitHub. Descarga el historial completo y usa permisos de lectura. Un fallo marca la ejecución en rojo: no deshace un push ni impide subir secretos por sí solo. Para exigirlo antes de fusionar se debe configurar como control obligatorio de la rama.

Estos detectores no garantizan ausencia de vulnerabilidades o secretos. No revisan las versiones instaladas del runtime, Windows, IIS, JavaScript del sitio ni la configuración real del hosting.

## Coincidencias históricas clasificadas

La primera revisión encontró dos coincidencias `generic-api-key` en las líneas 126 y 127 de `.vs/Barbería.slnx/config/applicationhost.config`, commit `13f061fbad9b2b1148e8baede04463b3686b663d`. Son los atributos `sessionKey` de los proveedores locales `AesProvider` e `IISWASOnlyAesProvider`, generados por IIS Express para su configuración protegida; no son credenciales de la base, correo o Meta.

`.gitleaksignore` exceptúa únicamente esas dos huellas exactas (commit, ruta, regla y línea). No exceptúa todo `.vs` en el historial ni otras claves. La carpeta ya está fuera del seguimiento actual y en `.gitignore`. No se reescribió el historial. Referencia: [configuración protegida de IIS](https://learn.microsoft.com/en-us/iis/manage/managing-your-configuration-settings/shared-configuration_264/).

Ante una credencial real expuesta, revocala o cambiala en el proveedor y actualizá su configuración privada. Borrar el archivo del último commit no la elimina del historial. No agregues una excepción para ocultarla y no pegues su valor en issues, informes o capturas.

## Publicación con HTTPS

`Web/Web.Release.config` prepara HTTPS para el sitio raíz `barberup.online` mediante IIS URL Rewrite, admitido por [SmarterASP](https://www.smarterasp.net/support/kb/a345/redirect-http-to-https.aspx). Solo se aplica al publicar en Release; el desarrollo local conserva HTTP.

- HTTP GET/HEAD redirige a `https://barberup.online`, conservando ruta y consulta. El destino no depende del encabezado Host.
- Las escrituras recibidas por HTTP se rechazan con 403. El navegador debe abrir primero la página HTTPS antes de enviar formularios.
- Se permite el desafío ACME HTTP-01 para la renovación del certificado.
- Las cookies de producción requieren HTTPS, HttpOnly y SameSite Lax; la sesión usa cookies. Se desactiva trace, se ocultan errores detallados y se agregan nosniff y SAMEORIGIN.

Antes de publicar en otro dominio o en una subcarpeta hay que adaptar y verificar la redirección. HSTS y una CSP compatible con Web Forms quedan pendientes. Copiar el Web.config de desarrollo a producción omite estas transformaciones.

Esto no modifica el hosting automáticamente. Después de publicar se debe verificar que HTTP redirija, HTTPS funcione con certificado válido y la cookie de sesión tenga Secure/HttpOnly/SameSite. El paquete `Microsoft.Bcl.Cryptography` se fijó en 10.0.16 según el [aviso del proveedor](https://github.com/advisories/GHSA-jhxf-6qff-p2jg); actualizar ese paquete no actualiza los runtimes .NET instalados en la computadora o servidor.

La prueba `pwsh -NoProfile -File Pruebas/SeguridadPublicacion/VerificarPublicacion.ps1` aplica la transformación y levanta un IIS Express descartable con una página ficticia. Verifica redirección, rechazo de POST HTTP, acceso al desafío ACME y cookies/cabeceras HTTPS. Requiere Visual Studio 18 con herramientas web y el certificado de desarrollo de IIS Express válido y confiable en `localhost:44391`. No omite la validación TLS, no usa SQL ni envía mensajes; detiene únicamente su propio proceso al terminar. Deja el resultado en la carpeta privada de revisiones. No sustituye la comprobación posterior del hosting.

## Límite de intentos de ingreso

Web Forms y la API reservan cada intento válido de formulario antes de consultar la cuenta o verificar su contraseña. Comparten el código de `SeguridadCompartida` y la tabla `dbo.ControlIntentosIngreso` en SQL:

- Hasta 10 intentos por correo en 15 minutos, contando ingresos correctos e incorrectos. Los correos se normalizan sin distinguir mayúsculas ni espacios exteriores. El contador es global porque actualmente el correo de acceso es único entre barberías.
- Hasta 100 intentos por dirección de origen en 5 minutos, aunque cambie el correo. IPv4 y su representación IPv6 mapeada comparten contador. Solo se toma la dirección que entrega el servidor; el formulario y los encabezados enviados por el cliente no eligen el origen.
- HTTP 429 con `Retry-After` y un mensaje genérico, sin indicar si existe la cuenta. No modifica el usuario ni lo bloquea permanentemente. Los intentos rechazados no prolongan la ventana. El ingreso correcto tampoco reinicia contadores.
- Los contadores persisten al reciclar el pool, cambiar de sesión o pasar de Web a API. La reserva se serializa brevemente en SQL para no admitir más intentos por concurrencia; la contraseña se verifica después de liberar el bloqueo. Se limpian hasta 500 filas vencidas por reserva.
- Guarda tipo, huella SHA-256 de correo/origen, cantidad y vencimiento UTC. No guarda contraseñas, tokens, correos o IP en claro. Las huellas sirven para comparar; no garantizan anonimato.
- Si falla SQL o falta la tabla, el ingreso se rechaza con un mensaje genérico de disponibilidad. No se omite la protección.

Primero aplicar `BaseDeDatos/15_Local_ControlIntentosIngreso.sql` en `BarberiaDB` local. Es repetible y no reinicia contadores existentes. Antes de publicar, preparar y aplicar la migración equivalente en la base del hosting, junto con las migraciones multitenant anteriores que aún falten. Luego publicar Web/API. El script local protege su contexto y no debe ejecutarse directamente en otra base.

Si se incorpora un proxy o CDN, su configuración de direcciones de origen debe verificarse con una lista explícita de proxies confiables. No alcanza con leer `X-Forwarded-For`. Este límite no sustituye MFA ni la protección contra ataques distribuidos del proveedor.

Las pruebas SQL/HTTP están en `Pruebas/ControlIngreso`; las de API, en `Barberia.Api.Tests/LimiteIngresoTests.cs`. Usan cuentas ficticias y bases descartables. La rotación del identificador de sesión al ingresar sigue pendiente de revisión.
