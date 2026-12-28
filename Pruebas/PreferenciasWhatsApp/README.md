# Preferencias de recordatorios por WhatsApp

Prueba de la autorización del cliente con SQL Server local y formularios HTTP
reales. No se conecta a Meta, no envía mensajes ni lee tokens de WhatsApp.
Los usuarios y teléfonos del ensayo son ficticios.

Desde la raíz del repositorio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas\PreferenciasWhatsApp\PreferenciasWhatsApp.csproj /restore /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\PreferenciasWhatsApp\bin\Debug\net48\PreferenciasWhatsApp.exe'
```

Requiere SQL Server Express local, permisos para crear una base temporal e
IIS Express. El puerto localhost 53625 debe estar libre. El ejecutor solo usa
una base nueva con nombre validado `BarberUP_WA_Test_{12hex}` y la conexión
integrada de Windows; no utiliza la configuración de la base habitual ni la
del hosting. Aplica el esquema aislado y las migraciones 07, 08, 09 y 12; la
última se aplica dos veces para comprobar idempotencia. No crea consentimientos
para clientes existentes.

El proceso IIS temporal recibe esa base por variable de proceso. Se detiene
solo ese proceso al terminar y se elimina únicamente la base temporal creada
por el ensayo, también ante errores. El IIS habitual de la usuaria continúa.

Se comprueban el consentimiento por defecto desactivado, normalización sin
adivinar prefijos, entradas inválidas, altas simultáneas, fecha de autorización,
cambio de número, retirada del permiso y eliminación de ese destino. También
las claves de SQL, las restricciones de perfil y versión de credenciales.

Por HTTP se utilizan el ingreso normal, cookies, ViewState, validación de
eventos y token de formulario. Se verifican identidad tomada de la sesión,
IDs manipulados, otra persona de la misma barbería, otra barbería, personal,
acceso anónimo, caché, validación del servidor, retirada y sesión revocada.

El resultado se guarda en `resultado-2026-12-19.json`, sin contraseñas, cookies,
ViewState, tokens ni teléfonos reales. Este ensayo registra autorización;
no verifica la posesión del número, una entrega de WhatsApp ni la aprobación
de plantillas. Los envíos automáticos siguen pendientes.

El 19/12/2026 pasaron 44 comprobaciones. La base temporal se eliminó, el IIS
temporal se detuvo y no se enviaron mensajes. La migración 12 también se aplicó
en la base local habitual: la tabla empezó con cero preferencias, sin otorgar
autorizaciones a clientes existentes. El hosting no se modificó.
