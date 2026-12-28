# Plantilla de recordatorio de turno

Preparada el 19/12/2026. Ese mismo día la usuaria completó la creación en Meta;
la captura del panel muestra **En revisión**, categoría **Utilidad** e idioma
**Spanish (ARG)**. La aprobación y el envío real de esta plantilla siguen pendientes.
Este documento no activa envíos automáticos.

## Datos para WhatsApp Manager

- Nombre propuesto: `barberup_recordatorio_turno_v1`.
- Categoría propuesta: **Utilidad / Utility**, por recordar una reserva existente,
  sin promociones. Meta determina la categoría y la aprobación finales.
- Idioma elegido: **Spanish (ARG)**, cuyo código es `es_AR` según la referencia
  de idiomas de Meta. El programa debe enviar ese mismo código.
- Parámetros: **posicionales / numéricos**, del `{{1}}` al `{{6}}`.
- Componentes para esta primera versión: solo cuerpo de texto, sin encabezado,
  imágenes ni botones. Es el formato que admite el enviador ya probado.

## Cuerpo para copiar

```text
Hola {{1}}. Te recordamos tu turno en {{2}} el {{3}} a las {{4}} (hora de Argentina).
Servicio reservado: {{5}}.
Tu barbero: {{6}}.
Si necesitás cambiar o cancelar la reserva, contactá a tu barbería.
Gracias por reservar con BarberUP.
```

Usar fecha y hora explícitas evita depender de la palabra «mañana» si el proceso
se ejecuta con demora. El programador seguirá apuntando a 24 horas antes del turno.

## Ejemplos ficticios para la revisión

| Posición | Dato | Ejemplo ficticio |
| --- | --- | --- |
| `{{1}}` | Nombre del cliente | Ana |
| `{{2}}` | Nombre de su barbería | Barbería de ejemplo |
| `{{3}}` | Fecha del turno, en Argentina | 22 de diciembre de 2026 |
| `{{4}}` | Hora local | 18:00 |
| `{{5}}` | Servicio reservado | Corte de pelo |
| `{{6}}` | Nombre del barbero | Martín |

En C#, el arreglo `valores` debe conservar este orden. El nombre de plantilla,
el idioma y la cantidad de variables deben coincidir con la versión aprobada.

## Primer paso en Meta

Abrir [Plantillas de WhatsApp Manager](https://business.facebook.com/latest/whatsapp_manager/message_templates)
y seleccionar la cuenta de WhatsApp que corresponde al emisor. Comprobar si
ofrece **Crear plantilla**. Si la cuenta de prueba no permite crear plantillas,
conservar este borrador y verificar los requisitos que indique Meta antes de
configurar una cuenta o un número de producción. No cambiar de cuenta ni de
número para evadir una restricción.

La creación ya se completó; la aprobación y una nueva prueba manual con esta
plantilla siguen pendientes. El éxito con Jasper's Market acredita el transporte
del mensaje de demostración, no la aprobación de este recordatorio.

## Clase de C# preparada

`Notificaciones/PlantillaRecordatorioWhatsApp.cs` define el nombre previsto, el
idioma y `CrearValores(barberiaId, recordatorio)`. Devuelve seis textos en el orden
de esta plantilla, con fecha en español y hora de 24 horas. Usa `FechaHoraLocal`
sin convertirla a la zona del servidor y rechaza una fecha UTC o sin inicializar.

El ID debe proceder de un contexto de servidor autorizado. La clase comprueba
que sea positivo y coincida con `recordatorio.BarberiaId`; esto no sustituye la
autorización web ni la verificación en SQL de las relaciones de la reserva.
Rechaza datos de texto vacíos. No consulta SQL, elige un teléfono, carga tokens,
envía mensajes ni consume la cola de correo. Todavía no se invoca desde un
procesador automático.

Validación local del 19/12/2026: compilación Release correcta y 45 comprobaciones
en `Pruebas/WhatsAppSimulado`. Incluyen el JSON resultante con los seis valores,
una cultura de proceso diferente, dos barberías y rechazos antes del transporte.
Se usaron datos ficticios, sin consultar SQL ni enviar mensajes a Meta.

## Conexión con los turnos: trabajo posterior

La dueña confirmó el 19/12/2026 que se deben conservar los recordatorios por
correo además de WhatsApp. El procesador de correo existente mantiene su canal;
incorporar WhatsApp no debe reemplazarlo ni consumir sus pendientes. Se deben
enviar ambos avisos cuando cada canal esté habilitado y tenga los datos y permisos
correspondientes. Los errores de un canal se gestionan de forma independiente.

La pantalla local `/b/{slug}/avisos`, accesible desde Mi cuenta, permite que el
cliente guarde su número y autorice o retire recordatorios de su barbería. La
migración 12 agrega preferencias independientes del teléfono de contacto, del
correo y de la cola de recordatorios existente. La autorización empieza desactivada
y solo puede darla la propia cuenta Cliente, con el local y la ficha resueltos
en el servidor. El número se normaliza sin agregar ni quitar prefijos nacionales.

Esto registra la autorización, pero no verifica la posesión del teléfono ni
activa envíos reales.

## Programación local con transporte simulado

El 19/12/2026 se implementaron `RecordatorioWhatsAppDatos` y
`ProcesadorRecordatoriosWhatsApp`. El script 13 crea una cola independiente
por barbería, turno y fecha; el DTO propio lleva el destino autorizado y los
datos actuales de la reserva al preparador de plantilla. No se reutilizan los
estados ni se consumen pendientes del correo.

Cada instancia del procesador está asociada a una barbería y exige un
`IEnviadorRecordatorioWhatsApp` de ese mismo local. No tiene transporte real por
defecto ni un modo de ejecución real agregado a la consola. Se agregó el adaptador
`EnviadorRecordatorioMeta`, probado con HTTP simulado y bloqueado si su configuración
no está habilitada explícitamente. Las herramientas privadas solo guardan
configuraciones desactivadas y permiten comprobar el emisor mediante GET.

El aviso se programa 24 horas antes usando Argentina Standard Time y UTC en SQL.
No se genera para turnos creados/reprogramados con menos de 24 horas. Se recuperan
pendientes dentro de una hora; al superar ese margen se cancelan. Antes de iniciar
se revalidan local, reserva confirmada, cliente, servicio, barbero, cuenta del
cliente y autorización de WhatsApp. Se toma el número autorizado vigente.

Una reserva de cinco minutos protege la fase anterior al envío. La transición
a `Enviando` se guarda en SQL antes de llamar al emisor. Si el proceso cae luego
de ese punto, no se vuelve a intentar automáticamente: puede haber enviado.
La revocación o modificación evita envíos todavía no iniciados; no puede retirar
un mensaje que ya se haya enviado o cuya solicitud haya comenzado.

| Estado | Significado |
| --- | --- |
| Pendiente | Programado, todavía sin iniciar |
| Enviando | Se inició el intento; conserva la reserva del propietario |
| Aceptado | El emisor devolvió un ID; no implica entrega al teléfono |
| Cancelado | Turno, permiso o ventana de tiempo no vigentes antes de iniciar |
| DatosInvalidos | Faltaron datos para armar la plantilla antes de llamar al emisor |
| Incierto | Fallo, respuesta sin ID o caída con resultado no confirmado |

Los errores se guardan como categoría, sin detalle privado del proveedor.
No se promete entrega exactamente una vez. Los resultados inciertos requieren
conciliación antes de decidir otro intento; esta etapa no incorpora una acción
de reenvío manual ni webhooks. Una aceptación tardía del propietario original
puede registrarse sin realizar otra llamada.

Validación local: 47 comprobaciones SQL y HTTP simulado en
`Pruebas/RecordatoriosWhatsApp`, incluida la independencia del correo con SMTP
simulado. La base temporal se eliminó y no se enviaron mensajes reales.

## Pendientes para activar el envío real

- Completar la verificación del destino autorizado. La cola ya obtiene el número
  de la preferencia asociada al cliente y la barbería del turno, sin aceptar un
  destinatario arbitrario desde una petición web.
- Completar la configuración privada real del emisor y la plantilla aprobada de
  cada local, con revisión de la asociación del activo de Meta y permisos adecuados.
  El cargador por prefijo y el adaptador están preparados; todavía no se conectó
  un procesador real a esa configuración ni se activaron envíos.
- Integrar los estados posteriores de Meta y la conciliación de resultados
  inciertos; la aceptación ya se registra separada de la entrega, sin reintentos
  automáticos ante incertidumbre.
- Confirmar la aprobación, probar el recordatorio real, preparar la configuración
  privada y su ejecución en el servidor. El hosting sigue sin cambios.

## Fuentes

- [Plantillas: creación, idioma y variables posicionales](https://developers.facebook.com/documentation/business-messaging/whatsapp/templates/overview).
- [Plantillas de utilidad](https://developers.facebook.com/documentation/business-messaging/whatsapp/templates/utility-templates/utility-templates/).
- [Idiomas admitidos: Spanish (ARG), es_AR](https://developers.facebook.com/documentation/business-messaging/whatsapp/templates/supported-languages).
