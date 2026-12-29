# Actualización guiada del hosting

Destino preparado: `db_ad2132_barberup`. El relevamiento mostró las cinco tablas originales de `05_Hosting_Esquema.sql`, sin `Barberias` ni columnas `BarberiaId`. La dueña confirmó que la instalación se utilizó únicamente para sus pruebas, por lo que los registros iniciales se conservan en una barbería llamada BarberUP, enlace `barberup`.

## Orden de trabajo

1. Guardar fuera del hosting una copia de la base y una de los archivos actuales. Los ZIP y BAK deben quedar fuera de la carpeta pública del sitio.
2. Abrir `01_VerificarAntes.sql` en SSMS conectado a la base indicada, ejecutarlo y revisar su resultado. Solo lee estructura, relaciones y recuentos. No publica correos ni hashes.
3. Preparar la publicación Web en Release, con su Web.config transformado y conexión privada del hosting. La API es otra aplicación; no se copia su proyecto dentro de la Web Forms.
4. Poner la Web en mantenimiento antes de actualizar SQL y subir archivos. Usar `app_offline.htm` en la raíz de la aplicación ASP.NET mientras dura el reemplazo, sin quitar todavía los archivos actuales. Verificar que se muestre el mantenimiento.
5. Ejecutar completo `02_Actualizar.sql` en una consulta nueva de SSMS, sin una transacción abierta y sin modo SQLCMD. Mantener la Web en mantenimiento mientras se aplica la actualización y se sube la publicación nueva.
6. Ejecutar `03_VerificarDespues.sql` y comparar los recuentos. El script comprueba relaciones por barbería, restricciones activas y las tablas requeridas.
7. Subir el contenido de la carpeta publicada, conservando fotos y archivos subidos en producción. Mantener `BARBERUP_DB_CONNECTION` en el pool. No subir las bases, las credenciales locales de correo/WhatsApp ni los archivos de pruebas.
8. Quitar `app_offline.htm` y probar HTTPS, `/b/barberup`, servicios/barberos, cuentas existentes y permisos. Completar la inicialización privada de TotalManager y las pruebas de dos locales antes de entregar acceso a terceros. Correo, tareas programadas y WhatsApp de producción requieren su propia configuración y verificación.

Estos pasos son una guía operativa; se realizan por etapas con la usuaria. La preparación local no ejecuta nada contra el servidor remoto.

El uso de `app_offline.htm` durante el reemplazo está documentado en [la guía de despliegue Web Forms de Microsoft](https://learn.microsoft.com/en-us/aspnet/web-forms/overview/deployment/visual-studio-web-deployment/deploying-a-code-update).

## Qué conserva y qué agrega

- Conserva las filas, IDs, contraseñas, roles, precios, fotos referenciadas, fechas y estados originales. Agrega su pertenencia al local inicial. No crea cuentas TotalManager ni transforma una cuenta existente en global.
- Agrega las relaciones multitenant de 07/08, slugs de 09 y estructuras de recuperación, recordatorios, consentimiento, configuración del local y control de ingreso de 10–15.
- No asigna una barbería por defecto a las altas futuras. Cada operación de la aplicación debe indicar su local autorizado.
- Las reservas anteriores conservan `AgendaActualizadaUtc = NULL`; no se inventa una fecha de creación. No se otorga consentimiento ni se activan envíos.
- La actualización completa está dentro de una transacción. Si falla un paso, se revierte el conjunto. Bloquea las tablas originales durante la preparación y verifica el contexto antes de escribir.
- `BarberUPMigraciones` registra `20261226_multitenant_v1`. Una repetición verifica el resultado y no vuelve a asignar registros ni reinicia claves, versiones o datos de otros locales. Si ya hay una migración parcial sin ese registro, se detiene para revisar el caso.

El estado del hosting se vuelve a comprobar mediante el archivo 01 antes de ejecutar el 02. No se debe adaptar este paquete a una instalación con varios negocios mezclados sin definir antes su asignación.

## Fuente reproducible

`GenerarActualizacion.ps1` arma el archivo 02 a partir del fragmento `BaseInicial.sql.inc` y los scripts locales 07–15. Adapta explícitamente el nombre de la base; los originales conservan sus guardas de desarrollo local. `BaseInicial.sql.inc` es un fragmento del generador, no un paso que se ejecute por separado.

```powershell
pwsh -NoProfile -File BaseDeDatos/Hosting/GenerarActualizacion.ps1
```

La prueba `Pruebas/MigracionHosting` crea una base descartable de SQL Express desde el esquema original 05, con registros ficticios. Comprueba conservación de los valores originales, rollback ante un fallo intermedio, repetición con nuevos locales, roles, relaciones y ausencia de envíos. No usa la copia de datos reales ni se conecta al hosting.

La preparación completó 29 comprobaciones correctas; el resultado queda en `Pruebas/MigracionHosting/resultado.json`.

## Estado verificado en el hosting

La operadora descargó las copias SQL y web, mantuvo el sitio con `app_offline.htm`,
ejecutó 02 y confirmó el mensaje final de transacción completada. Luego extrajo la
publicación en `/barberup`, inicializó el primer TotalManager y actualizó en privado
`BARBERUP_DB_CONNECTION` en el pool después de cambiar la contraseña SQL.

Se comprobaron respuestas HTTPS correctas para el ingreso y el enlace público.
La operadora confirmó ingreso a TotalManager, guardado de configuración del local,
apertura de su contacto WhatsApp, registro e ingreso de un cliente de prueba,
reserva confirmada y guardado de preferencias de avisos. No se verificó todavía
la entrega automática de un recordatorio desde el hosting.

El enlace público rechaza actualmente una sesión global de TotalManager mediante
el control de pertenencia de `PaginaBarberia`. La vista de visitante se comprobó
en incógnito; este comportamiento no constituye una previsualización global.

## Programador externo: preparación posterior

El panel mostró 0/0 tareas básicas y 0/0 tareas de Windows. Se consultaron las
cuotas sin comprar: una tarea dedicada por USD 19,95 anuales y tres tareas por
USD 30 anuales. La dueña eligió mantener el costo del hosting y buscar otra opción.

La integración nueva de QStash tiene un esquema adicional en
`04_ProgramadorAvisos.sql`, independiente de la migración inicial. La operadora lo
ejecutó en el hosting y compartió el mensaje final `Programador preparado. Los
envios requieren configuracion y activacion separadas.`, con finalización el
26/12/2026 a las 21:06:20, hora de Argentina. Ese esquema agrega el control de
ejecuciones sin crear cuentas ni turnos ni activar envíos.
El handler y sus dependencias ya se publicaron mediante el recorrido guiado;
su configuración se completó inicialmente en modo de verificación. La programación
de QStash ya está activa y la operadora habilitó `procesar` tras completar el
correo. Una recuperación de su propia cuenta llegó a Gmail desde el hosting.
El transporte WhatsApp del hosting sigue pendiente.
Ver `Herramientas/Programador/README.md` para el despliegue y las pruebas por etapas.

La ampliación ya cuenta con 268 comprobaciones locales correctas y un paquete
Release revisado en `Documents\BarberUP-Publicacion\Avisos-QStash-20261226` de la
operadora. Las variables de QStash ya se agregaron en el hosting mediante el
recorrido guiado. La cuenta de Upstash ya está
creada y el plugin conectado; la consulta de metadatos mostró QStash Free en sus
dos regiones y ninguna programación existente al realizar esa comprobación.

La operadora creó una copia de los archivos actuales llamada `comprimido2.zip`
(excluyendo App_Data, que contiene paquetes anteriores), la movió a App_Data y
confirmó su descarga a la PC. Después subió el ZIP nuevo de QStash a
`/barberup/App_Data` y el archivo `app_offline.htm` a `/barberup`.
La comprobación HTTPS devolvió 503 con el título de la página de mantenimiento
esperada. La cola mostró extracción correcta del ZIP nuevo en `/barberup` el
26/12/2026 a las 21:56. La operadora retiró `app_offline.htm` y la comprobación
HTTPS anónima confirmó 200 para `/b/barberup` e `/Ingresar.aspx`, sin error ASP.
`GET /ProcesarAvisos.ashx` devolvió 405 y `METHOD_NOT_ALLOWED`, confirmando la
carga de la nueva ruta. Tras configurar el programador en modo `verificar`, la
petición sin firma recibió 401. Una señal `{}` desde QStash US, sin reintentos,
quedó registrada como `DELIVERED` con HTTP 200. No se ejecutaron transportes de
correo ni WhatsApp. Luego se comprobó una sola programación activa en US Region:
POST, cuerpo `{}`, cada cinco minutos, dos reintentos y timeout de 120 segundos.
Su primera ejecución automática figura como `SUCCESS` a las 19:25 de Argentina
del 27/12/2026. Después, la operadora completó SMTP y la clave de recuperación,
solicitó el correo desde el formulario y cambió el modo a `procesar`. Una señal
firmada completó el ciclo y Gmail confirmó la entrega en INBOX del correo de
recuperación a las 19:58:29 de Argentina. El correo está habilitado; WhatsApp
continúa pendiente de configuración y prueba desde el hosting.

El acceso de Meta está pendiente: la creación del usuario técnico falló con un
error genérico y el portfolio muestra una restricción para anuncios y públicos.
La operadora solicitó revisión y recibió confirmación de recepción, con un plazo
habitual de menos de 48 horas que Meta aclara que puede extenderse. Ese aviso no
confirma el alcance sobre WhatsApp. Su token y el flag de habilitación siguen
pendientes; la configuración del correo y QStash permanece activa.
