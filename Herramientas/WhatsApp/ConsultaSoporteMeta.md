# Consulta a Meta y seguimiento

La operadora autorizo expresamente enviar la consulta al asistente de ayuda
de Meta desde su cuenta. Se envio el siguiente mensaje en Inicio de ayuda
para empresas y se comprobo que quedo en la conversacion:

> Estoy desarrollando BarberUP. Mi software factory todavia no esta registrada
> y la cuenta de prueba de WhatsApp esta restringida. Que procedimiento
> autorizado puedo seguir para revisar ese bloqueo y continuar las pruebas
> como desarrolladora?

Se envio una aclaracion dentro de la misma consulta: el destinatario de
prueba ya habia sido autorizado y los mensajes se recibieron anteriormente;
la ficha de `Test Messaging Account`, ID `1905278740473497`, sigue mostrando
la restriccion. Se pidio una revision especializada, el canal oficial y el
identificador de un caso nuevo si existia.

## Respuesta observada y limites

- El asistente anuncio una transferencia a soporte especializado, pero termino
  respondiendo con indicaciones generales. No se confirmo intervencion humana,
  un caso nuevo ni el levantamiento de la restriccion. Volvio a mostrar el
  caso anterior `1643340823635728` como cerrado.
- Afirmo que existe un bloqueo administrativo del portfolio por un perfil
  incompleto. Esta afirmacion del asistente no fue corroborada con una
  respuesta de API, un diagnostico descargado ni una revision humana.
- Su explicacion del error 131031 como destinatario no autorizado no coincide
  con la [referencia oficial de errores](https://developers.facebook.com/documentation/business-messaging/whatsapp/support/error-codes),
  que lo relaciona con restricciones de cuenta o datos de solicitud que no
  coinciden. No usar esa respuesta conversacional como causa confirmada.
- La consulta directa a Informacion del negocio si confirmo que estan vacios
  el nombre legal, la direccion, el telefono y el sitio web. Se abrio Editar
  informacion del negocio para revisar sus requisitos, sin ingresar ni
  guardar datos. No se enviaron documentos ni se inicio una verificacion.
- La app conserva el emisor de prueba `1511265038746152` y la cuenta de mensajes
  `1905278740473497`. Paso 1 muestra las tareas de numero y primer mensaje como
  completadas historicamente. Esto no prueba que un envio nuevo este permitido.
  No se genero un token ni se envio un mensaje de WhatsApp en esta consulta.

La siguiente informacion pendiente es si la operadora tiene su actividad
inscrita a su nombre, aunque la software factory no tenga registro propio.
No presumir la aceptacion de una constancia particular por parte de Meta.

## Evidencia tecnica posterior, no enviada al asistente

La otra app compartida por la operadora, `barberup`, ID `1673227230406260`,
tambien usa el emisor `1511265038746152` y la cuenta de prueba
`1905278740473497` del portfolio `2187299779091008`.

Su panel de pruebas muestra dos eventos `account_update` con
`time=1798315129` (26/12/2026, 16:58:49 segun la pantalla):

- `event=ACCOUNT_VIOLATION`, `violation_info.violation_type=SCRIPTED_BM`.
- `event=BUSINESS_VERIFICATION_NEEDED`, con
  `waba_info.waba_id=1905278740473497` y
  `waba_info.owner_business_id=2187299779091008`.

La consulta posterior al detalle oficial de la cuenta sigue mostrando
Cuenta restringida y el requisito de verificar el negocio. Esta evidencia
no demuestra cual fue la accion que Meta clasifico ni garantiza un
desbloqueo al completar el perfil. No se genero un token ni se cambio la
configuracion de produccion para usar la otra app.

La operadora informo despues que elimino la segunda app y conserva la app
original `1573196301284864`.

## Formulario de apelacion disponible

Se encontro una via adicional en Asistencia directa de Meta: Hacer una pregunta
permite seleccionar Dev: Account & WABA y Appeal Business Ban Decision. Se
completo un borrador con la cuenta de mensajes y el numero de prueba correctos,
los dos eventos tecnicos y la situacion real de la actividad sin registro.
La operadora autorizo expresamente el envio. Se presiono Submit una sola vez y
Meta confirmo la creacion del caso `29860065506958869`, con estado inicial
Abierto. No hay un desbloqueo ni un plazo de respuesta confirmado. El contenido
enviado y el enlace de seguimiento se conservan en
[ApelacionWhatsApp.md](ApelacionWhatsApp.md).

## Texto ampliado para soporte humano, no enviado

Estoy desarrollando BarberUP, una aplicacion de reservas para barberias y
producto de mi software factory, que todavia no esta registrada. Necesito
realizar pruebas de desarrollo con WhatsApp Cloud API, usando los activos de
prueba existentes y mi propio numero como destinatario autorizado.

- Portfolio comercial: BarberUp, ID `2187299779091008`.
- Aplicacion: BarberUP, ID `1573196301284864`, en modo de desarrollo.
- Cuenta de mensajes de prueba: Test Messaging Account, ID `1905278740473497`.
- Mi perfil figura con Control total del portfolio.
- En Mis apps, la tarjeta de la aplicacion muestra Negocio: BarberUp.

Al intentar crear un usuario del sistema con rol Employee y nombre
`Barberup recordatorios`, aparece solamente "Error al realizar la accion", sin
un codigo de error visible. Al recargar Usuarios del sistema, la lista sigue
vacia.

Ya solicite la revision de una restriccion publicitaria del 26/12/2026 y recibi
un correo de Meta que confirma el restablecimiento del acceso publicitario.
Sin embargo, al recargar el detalle de Test Messaging Account, sigue mostrando
"Cuenta restringida" y solicita verificar el negocio para poder enviar
mensajes. No envie una verificacion empresarial porque mi actividad todavia
no esta registrada y no dispongo de documentacion empresarial para acreditarla.

Por favor, indiquen el procedimiento autorizado para revisar la restriccion
de esta cuenta de prueba existente y si puedo continuar con pruebas limitadas
como desarrolladora mientras la actividad no esta registrada. Tambien necesito
saber el requisito concreto que impide crear el usuario del sistema.

El Inicio de ayuda lista el caso anterior `1643340823635728`, sobre error
131031, como completado el 17/12/2026. Al consultar su detalle, el asistente de
Meta indica que esta cerrado y que no puedo adjuntar archivos ni pedir una
actualizacion desde ese chat. Solicito orientacion sobre el canal adecuado
para tratar el bloqueo actual.

## Evidencia que puede adjuntarse

- Mensaje generico de error al crear el usuario.
- Pantalla de Personas que muestra Control total.
- Tarjeta de la app con el negocio asociado.
- Correo que confirma el restablecimiento del acceso publicitario.
- Detalle actual de la cuenta de prueba con la restriccion y el requisito de
  verificacion del negocio.

Las capturas deben mostrar solo la evidencia necesaria, sin contrasenas,
tokens ni la clave secreta de la app.
