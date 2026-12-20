# Enviador de WhatsApp: HTTP simulado

Estas pruebas llaman al método público `EnviarPlantillaAsync` con un
`HttpClient` cuyo transporte responde en memoria. El ejecutor no lee tokens
reales, variables de entorno ni la base de datos. No se conecta a Meta y no
envía mensajes a teléfonos reales. Todos los números, tokens e identificadores
de mensaje de los casos son ficticios.

Desde la raíz del repositorio, con MSBuild de Visual Studio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas\WhatsAppSimulado\WhatsAppSimulado.csproj /restore /t:Build /p:Configuration=Release /v:minimal /nologo
& '.\Pruebas\WhatsAppSimulado\bin\Release\net48\WhatsAppSimulado.exe'
```

Se comprueban:

- Método y URL HTTP, autorización Bearer por petición y contenido JSON UTF-8.
- Destinatario, plantilla, idioma, orden de variables y conservación de
  comillas, barras y caracteres acentuados.
- Rechazo de otra barbería o IDs inválidos antes de llamar al transporte.
- Rechazo de cada campo requerido si es nulo, vacío o contiene solamente
  espacios, antes de llamar al transporte.
- Propagación de errores HTTP y de transporte sin reenvíos automáticos.
- Liberación de recursos de las respuestas exitosas y fallidas.
- Dos enviadores de distintas barberías que comparten un `HttpClient` y
  realizan 16 peticiones concurrentes, sin mezclar sus datos o tokens.
- Consola de prueba privada: confirmación antes de abrir la conexión,
  cancelación, rechazo de emisor inválido, token ficticio de más de 600
  caracteres sin truncar ni imprimir y diagnóstico HTTP numérico sin secretos.
- Plantilla del recordatorio: seis variables de una reserva hasta el JSON HTTP,
  con fecha en español y hora local aunque el proceso use otra cultura. Dos
  barberías conservan sus propios datos; una reserva de otro local, incompleta
  o con una fecha UTC se rechaza antes de enviar. El cuerpo no agrega el correo
  ni el slug del cliente/local.
- Configuración inmutable por prefijo de barbería, sin fallback global, token
  omitido de la serialización habitual y envíos desactivados por defecto.
- Consulta del emisor con GET simulado, Bearer por petición, coincidencia de ID,
  rechazo de otro local y errores sin detalles privados.
- Adaptador de recordatorios con habilitación explícita y credenciales del local.
- Almacén local DPAPI: ida y vuelta con token largo, copia bajo otro ID rechazada,
  rutas privadas fuera del repositorio, reemplazo sin temporales y activación
  rechazada. Solo se utilizan archivos ficticios en una carpeta temporal validada,
  que se elimina al terminar; no se leen configuraciones privadas reales.
- Consola de configuración con confirmación GUARDAR, cancelación que conserva el
  archivo previo y mensajes de error que no imprimen el token.

La versión `v25.0` es un dato ficticio del contrato probado, no una consulta
a Meta sobre las versiones disponibles.

El 19/12/2026 la ejecución local pasó 67 comprobaciones, incluyendo las
16 peticiones concurrentes. La prueba terminó correctamente, sin llamadas
de red a Meta ni uso de credenciales reales.

El alcance es el enviador: no acredita entrega real por WhatsApp, aprobación
de plantillas, consentimiento del cliente, propiedad del teléfono en la base
de datos ni autorización de una sesión web. Esas verificaciones corresponden
a los próximos pasos de integración con los turnos y a una prueba real aparte.
Un ID de mensaje en la respuesta indica aceptación de la solicitud; la entrega
se comprueba mediante los estados posteriores que informa Meta.
