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

El resultado actual se guarda en `resultado-selector-pais.json`, sin contraseñas, cookies,
ViewState, tokens ni teléfonos reales. Este ensayo registra autorización;
no verifica la posesión del número, una entrega de WhatsApp ni la aprobación
de plantillas. Los envíos automáticos siguen pendientes.

El 19/12/2026 pasaron 44 comprobaciones. La base temporal se eliminó, el IIS
temporal se detuvo y no se enviaron mensajes. La migración 12 también se aplicó
en la base local habitual: la tabla empezó con cero preferencias, sin otorgar
autorizaciones a clientes existentes. El hosting no se modificó.

## Selector de país y número nacional

El formulario incluye un selector nativo de país/región y un campo de número
nacional. Argentina (+54) comienza seleccionada. Los prefijos compartidos se
agrupan y el servidor valida el prefijo contra el catálogo local.

La base conserva el formato internacional de dígitos que ya usaba. Al abrir el
formulario se separa ese número en prefijo y parte nacional, sin modificarlo.
Guardar vuelve a unir las partes; retirar el permiso no requiere un número válido.
No se ejecutan migraciones ni se cambian preferencias existentes automáticamente.

La batería agrega casos de Argentina sin 0, prefijos repetidos, conservación del
9 explícito, cero significativo de Italia, prefijos de tres dígitos y países que
comparten +1. Por HTTP comprueba país seleccionado, recuperación del número,
guardado de Uruguay, manipulación del selector y aislamiento entre dos barberías.
El informe histórico `resultado-2026-12-19.json` conserva las 44 comprobaciones
anteriores; el informe nuevo corresponde al formulario con selector.

Validación del selector: 66 comprobaciones SQL/HTTP correctas. La base temporal
se eliminó y solo se detuvo el IIS del ensayo; no se enviaron mensajes ni se
modificaron las preferencias o reservas de la base habitual.
