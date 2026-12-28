# Agregar BarberUP al celular

Publicado en `https://barberup.online` el 28 de diciembre de 2026. Verificación
de producción completada a las `17:11 UTC` (14:11 de Argentina): 18 controles
correctos, con solicitudes GET/HEAD y sin escrituras de datos ni envíos.

Validación local realizada: compilación Release correcta, ocho pruebas del
comportamiento del botón correctas y comprobaciones HTTP completas para los
locales `barberup` y `juanbarberia`. Se observó el aviso en Chrome con una vista
de 390 × 844. No se instaló en el equipo ni se comprobó todavía en un teléfono
físico. La instalación nativa de Chrome debe confirmarse en el dispositivo de
destino; las pruebas automáticas comprueban los estados de aceptación y rechazo.

Al abrir el enlace de una barbería, por ejemplo `/b/barberup`, el cliente puede
elegir **Agregar al celular**. En pantallas de hasta 991 px aparece una sugerencia
que puede cerrar durante siete días. El mismo botón queda disponible en el pie.
Si ya se abrió como aplicación, ambos se ocultan.

Cuando Chrome ofrece el diálogo nativo, el botón lo abre después del clic.
Cuando no está disponible, muestra instrucciones. En iPhone/iPad explica
Safari → Compartir → Agregar a pantalla de inicio. Si el enlace se abrió en el
navegador interno de otra app, indica abrirlo primero en el navegador del celular.
La persona confirma la instalación; recibir el enlace no crea un ícono por sí solo.

El manifiesto `Aplicacion.ashx?local=...` usa el nombre público y un identificador
estable por barbería. Su `start_url` conserva el local compartido, también cuando
se instala desde una página interna. Solo responde GET/HEAD, sin sesión ni datos
privados; locales inexistentes o pausados devuelven 404. El alcance es la raíz
de la aplicación para incluir las páginas Web Forms de navegación. La validación
existente del servidor sigue controlando qué cuenta accede a cada barbería.

Requiere HTTPS en producción. No incorpora funcionamiento sin internet ni un
service worker; las reservas y las cuentas continúan consultándose al servidor.
No depende de Meta, QStash, tiendas de aplicaciones ni nuevas variables de entorno.

## Publicación

Compilar y publicar Web en Release, como en las actualizaciones anteriores.
Los nuevos archivos están incluidos en `Web.csproj`. La actualización comprende
`Site.Master`, el ensamblado de Web en `bin`, `Aplicacion.ashx`,
`Content/instalar-app.css`, `Scripts/instalar-app.js` e íconos
`Imagenes/app-180.png`, `Imagenes/app-192.png` y el existente
`Imagenes/logo-barberia.png`. No necesita cambios de base de datos ni de Web.config.
Conservar la configuración privada del hosting durante la publicación.

También se preparó un ZIP de actualización en `Herramientas/Publicacion/bin/`,
con el ensamblado Release de Web, la MasterPage y los archivos de esta función.
El ZIP no incluye Web.config, conexiones, credenciales, fotos de clientes ni
cambios de base de datos.

## Publicación realizada

- Paquete: `BarberUP-acceso-celular-20261228-124718.zip`, 399084 bytes.
- Subido por la operadora a `/barberup/app_data/` después de que la extensión
  de Chrome no permitiera seleccionar archivos locales automáticamente.
- Respaldo previo, comprobado en el gestor de archivos:
  `/barberup/app_data/respaldo-acceso-celular-20261228/`, con `bin`, `Imagenes`
  y `Site.Master`. Se comprobó que el ensamblado anterior existe en su `bin`.
- Se usó `app_offline.htm` durante el reemplazo.
- Extracción desde App_Data hacia `/barberup/`: cola `4149344`, estado **Éxito**.
- Se retiró el mantenimiento moviendo `app_offline.htm` al respaldo privado;
  dejó de estar en la raíz del sitio. No se eliminó el respaldo.
- El gestor mantuvo `Web.config` con su tamaño y fecha previos. El ZIP no lo
  incluye; tampoco se cambiaron las variables del pool ni se ejecutó SQL.
- En Chrome se recargó la página real y se observó **Agregar al celular** en
  una vista de 390 × 844. Se restauró después el tamaño normal del navegador.

La comprobación de lectura en producción está en
`Pruebas/InstalacionApp/verificar-publicacion.cjs`. Su resultado local quedó en
`Herramientas/Publicacion/bin/resultado-acceso-celular-publicado.json`.
Confirmó página pública 200, manifiesto por local, metadatos de iPhone, íconos
PNG de 180/192/512, CSS/JS disponibles, servicios/ingreso/reserva, rechazo de un
local inexistente, respuesta HEAD y GET 405 del procesador de avisos. No se
crearon cuentas ni turnos durante esas comprobaciones.

Pendiente: confirmar la instalación física desde Safari en el iPhone de la
operadora y desde Chrome en Android. La inspección de producción no sustituye
esas pruebas en dispositivos.

## Comprobaciones antes de anunciarla

- Ejecutar las pruebas de [instalación](../../Pruebas/InstalacionApp/README.md).
- Confirmar en el sitio publicado que el manifiesto devuelve JSON y los íconos
  se descargan correctamente, sin iniciar sesión.
- Abrir un enlace desde WhatsApp en Android e iPhone y comprobar el camino
  al navegador externo cuando corresponda.
- Instalar con consentimiento en ambos dispositivos y abrir desde el ícono:
  debe mostrar el local compartido. Verificar ingreso y reserva con normalidad.
- Repetir con otro local para comprobar el destino e identificador por barbería.

Referencias: [criterios de Chrome](https://web.dev/articles/install-criteria),
[diálogo e instrucciones alternativas](https://web.dev/learn/pwa/installation-prompt),
[agregar una web en iPhone](https://support.apple.com/es-us/guide/iphone/iphea86e5236/ios).
