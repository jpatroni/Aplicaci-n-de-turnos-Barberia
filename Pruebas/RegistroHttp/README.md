# Pruebas de registro y aislamiento web por HTTP

Este ejecutable .NET 10 prueba la aplicación WebForms mediante solicitudes GET y
POST reales, cookies, ViewState y validación de eventos. No utiliza accesos de
autenticación especiales ni genera hashes o cuentas directamente en SQL.

## Entorno requerido

1. Una base SQL Server nueva llamada `BarberUP_HTTP_Test_` seguida de una marca
   hexadecimal de 12 caracteres. No utilizar `BarberiaDB` ni la base del hosting.
2. Ejecutar `Esquema.sql` sobre esa base pasando `@Marca` como parámetro. Crea
   dos barberías activas y una inactiva, con nombres que incluyen la marca.
   Incluye un servicio y un barbero activos por local, y opciones inactivas de A.
   Las tablas de clientes y cuentas quedan vacías.
3. Aplicar los scripts locales 07, 08 y 09 sobre esta base de pruebas, adaptando
   únicamente su comprobación de nombre de base en las copias de prueba.
4. Compilar Web y ejecutar una instancia independiente de IIS Express. Esa
   instancia debe recibir `BARBERUP_DB_CONNECTION` apuntando a la base temporal,
   escuchar en localhost y tener un puerto distinto al de la instancia habitual.

El ejecutable comprueba los nombres únicos de ambas barberías antes de enviar
un alta. Rechaza direcciones que no sean HTTP de loopback. El resultado no incluye
contraseñas, cookies ni hashes.

## Ejecución

Desde la raíz del repositorio, con IIS Express ya ejecutándose sobre el entorno
anterior:

```powershell
dotnet run --project Pruebas/RegistroHttp -- http://localhost:53619 MARCA_HEX_DE_12_CARACTERES RUTA_DEL_RESULTADO_JSON
```

Se debe utilizar una base vacía y una marca nueva en cada ejecución: los correos
de las altas dependen de esa marca. El ejecutable crea tres cuentas mediante el
formulario público: una en A, una en B y una tercera en A durante dos envíos
simultáneos del mismo correo.

Se puede agregar un cuarto argumento con la API local, por ejemplo
`http://localhost:53620`. La API debe usar la misma base aislada y una clave JWT
temporal, con su configuración de emisor y audiencia. La prueba obtiene tokens
mediante el login normal con las cuentas creadas por los formularios. Para esta
extensión se usan los servicios con IDs 1 y 2 del esquema de prueba, con nombres
`API A MARCA` y `API B MARCA`. No precargar cuentas ni perfiles del personal.

La extensión comprueba la autenticación real contra SQL, propietario y rol de la
respuesta, consultas limitadas al catálogo propio, IDs ajenos, campos manipulados
y prohibición de modificar el catálogo desde cuentas Cliente. Las claves y tokens
permanecen en memoria y no se incluyen en el resultado.

## Qué comprueba

- Resolución correcta de ambas barberías y rechazo de enlaces inválidos o inactivos.
- Validaciones de campos obligatorios en el servidor.
- Rechazo de un ViewState obtenido en A y enviado a B.
- Alta válida con campos `BarberiaId`, `ClienteId` y `Perfil` manipulados.
- Errores genéricos al reutilizar un correo del mismo local o de otro local.
- Dos envíos simultáneos del mismo correo: un alta exitosa y un rechazo.
- Login con las contraseñas utilizadas en las altas y lectura de la ficha propia.
- La URL de Mi cuenta no sustituye al cliente de la sesión.
- Un cliente no puede entrar al alta de Recepción, su agenda ni al registro
  público mientras conserva su sesión autenticada.
- Una contraseña incorrecta no concede una sesión de cliente.
- Catálogos y equipo públicos distintos por enlace, sin mostrar opciones inactivas.
- Navegación propia del local y rechazo de una cuenta A en las pantallas de B.
- Ingreso por el enlace B con credenciales A rechazado sin crear sesión.
- Reservas por el formulario real de ambos locales, disponibilidad desde SQL y
  confirmación en la cuenta propia pese a parámetros de cliente/local manipulados.
- Conservación del servicio elegido en el catálogo después del ingreso.

La comprobación posterior en SQL debe confirmar tres cuentas y tres fichas,
todos con perfil Cliente y la barbería esperada en ambas tablas, cero fichas
huérfanas, ningún registro de los formularios rechazados, hashes PBKDF2 y dos
turnos con cliente, servicio y barbero del mismo local.

Al finalizar, detener únicamente la instancia de IIS Express creada para esta
prueba y eliminar únicamente la base temporal cuyo nombre coincide con la marca.

## Resultado del 14 de diciembre de 2026

`resultado-2026-12-14.json` registra 20 comprobaciones HTTP correctas y la
verificación posterior de SQL. La base temporal fue eliminada. La base local
habitual conservó 12 fichas, seis cuentas y nueve turnos.

`resultado-web-2026-12-14.json` registra la ampliación posterior: 63 comprobaciones
HTTP correctas, dos reservas reales y cuatro comprobaciones de Datos contra SQL.
Se verificaron el historial propio, el rechazo del historial ajeno y la ausencia
de disponibilidad para barberos ajenos o inactivos. El esquema temporal y sus
servidores se eliminaron al terminar.

La prueba inicial detectó un fallo MAC en todos los envíos del registro: una
sesión anónima vacía podía cambiar su identificador entre GET y POST. La página
ahora persiste un token aleatorio en la sesión y combina ese token con el slug
para `ViewStateUserKey`. Se mantuvo la validación MAC y el aislamiento por local.

Esta prueba no verifica el alta exitosa desde Recepción o Administración,
el panel TotalManager ni todas las superficies de aislamiento de la plataforma.
