# Aislamiento por barbería: estado local

Actualizado el 14 de diciembre de 2026. Estos cambios están en desarrollo local.
La conversión multitenant todavía no está lista para publicarse con varios locales.

## Alta de clientes

- Recepción y Administración toman `BarberiaId` de la sesión autenticada.
- El registro público es anónimo y exige `/b/{slug}/registro`.
  El servidor consulta ese slug y obtiene el identificador de una barbería activa.
  El enlace identifica un destino público; no concede permisos sobre fichas existentes.
- El acceso directo a `RegistrateForm.aspx`, los enlaces desconocidos y los locales
  inactivos no habilitan el registro. No se utiliza una barbería por defecto.
- Ningún campo del formulario ni parámetro `BarberiaId` selecciona el propietario.
- La ficha y la cuenta se crean en una transacción. Se verifica la barbería activa
  dentro de esa operación. El registro crea siempre un usuario Cliente.
- `ViewStateUserKey` depende de la sesión y la barbería para no reutilizar el estado
  de un formulario entre locales. Los mensajes de registro no informan que una cuenta
  existe en otra barbería.
- La carga de la cuenta WebForms exige que la ficha y el usuario tengan la misma
  barbería y que esta esté activa. TotalManager conserva su condición global.

## Esquema local

Los scripts siguientes verifican `DB_NAME()` y deben ejecutarse sobre `BarberiaDB`
local. No están preparados para ejecutarse directamente sobre el hosting.

| Archivo | Protección |
| --- | --- |
| `07_Local_TurnosPorBarberia.sql` | Barbería obligatoria en turnos y claves compuestas con cliente, barbero y servicio. |
| `08_Local_CuentasYClientesPorBarberia.sql` | Barbería obligatoria en fichas, perfiles coherentes y clave compuesta entre cuenta y ficha. |
| `09_Local_EnlacesDeRegistro.sql` | Slug público con formato válido y unicidad por local. |

Los scripts conservan datos existentes y se pueden repetir. Si detectan relaciones
incoherentes, abortan el cambio. El esquema previo de barberías y asignación de
`BarberiaId` se preparó manualmente; falta versionar esos pasos antes de preparar
una migración completa del hosting.

El enlace de registro local de la barbería BarberUP es `/b/barberup/registro`.
No se desplegó este enlace en producción. El inicio público por barbería todavía
requiere su propio contexto y sus consultas filtradas.

## Verificación realizada

- Compilación de Web, Datos y Dominio correcta.
- Esquema 08 y 09 aplicado dos veces sobre una base temporal sin cuentas: válido
  e idempotente. La relación SQL cuenta-ficha verifica ambas columnas y está activa.
- 14 casos de consulta de slugs: local correcto, desconocido, inactivo y formatos
  inválidos, incluyendo una entrada de inyección SQL.
- Ocho validaciones de alta rechazadas antes de escribir: contexto inválido,
  propietario incompatible, ficha existente, hash inválido y correo inválido.
- Tras aplicar las migraciones locales se conservaron 12 fichas, seis cuentas
  y nueve turnos; no hay cuentas vinculadas con fichas ajenas.

En un primer intento, la revisión automática bloqueó un comando que creaba
cuentas de ejemplo y otro de precompilación adicional. Esos comandos no se
ejecutaron ni se cambiaron políticas para ejecutarlos.

La verificación posterior utilizó el formulario público normal por HTTP sobre
una base temporal sin cuentas precargadas. `Pruebas/RegistroHttp` contiene el
ejecutable, su esquema y el resultado del 14 de diciembre de 2026:

- 20 comprobaciones HTTP correctas: altas en dos locales, login, validaciones,
  formularios cruzados, campos de propietario manipulados, correos duplicados,
  envíos simultáneos y rechazo de accesos de Cliente a pantallas del personal.
- Verificación posterior en SQL: tres cuentas y tres fichas, con perfil Cliente
  y barbería correctos; cero fichas huérfanas o relaciones entre locales distintos.
  Las contraseñas quedaron almacenadas como hashes PBKDF2.
- El entorno temporal se eliminó y la base local habitual conservó sus datos.

La prueba encontró un error MAC al enviar el formulario: una sesión anónima vacía
podía cambiar su identificador entre GET y POST. Se corrigió persistiendo un token
en la sesión y combinándolo con el slug para `ViewStateUserKey`, sin desactivar
la validación MAC.

**Sigue pendiente el alta exitosa por HTTP desde Recepción o Administración.**
Estas pruebas del registro público no certifican ausencia total de fugas ni
completan los pendientes de API, catálogos y otras superficies indicados abajo.

## Pendientes antes de habilitar varios locales

- Filtrar la API: `ConsultaServiciosSql` y `ConsultaUsuariosSql` aún tienen
  consultas generales y el JWT aún necesita el contexto de barbería.
- Resolver la barbería en Inicio y Servicios y eliminar sus consultas globales.
- Exigir barbería en las consultas de Mi cuenta y en la disponibilidad de turnos.
  Quitar sobrecargas generales de Datos cuando se adapten sus consumidores.
- Revisar archivos, fotos, cachés, sesiones, exportaciones y mensajes de error
  como superficies de aislamiento, con pruebas de acceso entre locales.
- El correo de acceso sigue siendo globalmente único. Hay que definir y probar
  el modelo de identidad para clientes de varios locales antes de cambiar esa
  restricción; cambiarla sola volvería ambiguo el login actual de la API.
- Implementar el panel TotalManager y el alta de administradores y recepcionistas
  sin permitir que un administrador local cree o asigne cuentas de otro local.
- Mantener pruebas reproducibles de aislamiento, ejecutar pruebas HTTP con
  identidades de al menos dos barberías y preparar una migración completa y
  verificada antes del despliegue.
