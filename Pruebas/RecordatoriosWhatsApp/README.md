# Recordatorios de WhatsApp: SQL y transporte simulado

Ejecutar desde la raíz del repositorio, con SQL Server Express e IIS/.NET Framework
instalados. No inicia IIS ni consulta la base habitual: Web solo aporta las mismas
reglas de contraseña utilizadas por los otros ejecutores de prueba.

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas\RecordatoriosWhatsApp\RecordatoriosWhatsApp.csproj /restore /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\RecordatoriosWhatsApp\bin\Debug\net48\RecordatoriosWhatsApp.exe'
```

El ejecutor crea únicamente `BarberUP_WAQ_Test_{12hex}` con conexión integrada
local, valida ese nombre y aplica las migraciones sobre la copia del esquema de
pruebas. Ejecuta dos veces la migración 13. Todas las cuentas, teléfonos, tokens
e identificadores de aceptación son ficticios. La base temporal se elimina en
`finally`; no se modifican la base habitual ni el hosting.

El `IEnviadorRecordatorioWhatsApp` de este proyecto llama al `EnviadorWhatsApp`
real con un `HttpClient` cuyo handler solo fabrica respuestas en memoria. No hay
handler de red interno ni credenciales reales. El correo utiliza otro emisor
simulado; no hay conexiones a Meta ni SMTP.

El 19/12/2026 pasaron **47 comprobaciones**. Cubren:

- Alta idempotente, consentimiento, 24 horas antes en la zona de Argentina y
  ausencia de envíos anticipados.
- Reserva SQL, autorización vigente, seis valores de plantilla, JSON del enviador
  y registro de aceptación de dos barberías con emisores diferentes.
- Independencia de las colas: WhatsApp no consume el mail, y el correo sigue
  pudiendo procesarse por separado.
- Cancelaciones, cambios de horario, vuelta al horario original, retiro del
  permiso y número autorizado actualizado antes de iniciar el envío.
- Bajas del local, cliente, servicio o barbero, y autorización incoherente con
  la cuenta del cliente.
- Preparadores y procesadores concurrentes, reservas abandonadas antes de
  iniciar y rechazo de operaciones de un propietario anterior o de otro local.
- Resultado incierto, respuesta sin ID, caída después de iniciar y aceptación
  tardía, sin reenvíos automáticos ante incertidumbre.
- Reservas con menos de 24 horas, margen de recuperación de una hora, claves
  compuestas y ausencia de teléfonos/tokens/cuerpos duplicados en la cola.

`resultado-2026-12-19.json` registra las comprobaciones y la eliminación de la
base temporal. La prueba acredita el flujo con transportes simulados; no acredita
aprobación de la plantilla, propiedad del teléfono, permisos de una cuenta de
producción, entrega real ni ejecución programada en el hosting.

Después de verificar el ensayo se aplicó la migración 13 en `BarberiaDB` local.
La cola comenzó con cero filas; no se llamó al preparador ni se inició un
procesador sobre la base habitual. El hosting se mantuvo sin cambios.
