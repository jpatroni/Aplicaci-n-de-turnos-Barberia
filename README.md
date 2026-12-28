# Sistema de turnos para barbería

TP integrador. La idea es organizar los servicios, los clientes, los barberos y sus turnos. Lo vamos desarrollando según las etapas de la materia.

## Qué hicimos hasta ahora

- Los clientes se registran, ingresan y reservan un turno eligiendo servicio, barbero, fecha y horario disponible. **La reserva se guarda en SQL Server** con estado Confirmado; antes de guardar se vuelve a comprobar que el horario esté libre.
- En Mi cuenta, cada cliente ve sus turnos. Recepción reserva para un cliente, consulta la agenda del día y cancela o reprograma turnos.
- Administración gestiona servicios, barberos y clientes.
- Cada barbería ve solamente sus datos. El panel TotalManager permite crear, pausar y reactivar locales.
- Hay recuperación de contraseña y recordatorios por correo. La cola de WhatsApp está preparada, pero todavía no envía recordatorios reales.
- Barberia.Api ofrece el ingreso con JWT y el catálogo de servicios. Todavía no permite reservar turnos.

El trabajo multitenant está en desarrollo local y falta completarlo antes de publicarlo con varios locales. El detalle y los pendientes están en [README_Multitenant.md](BaseDeDatos/README_Multitenant.md) y [PLAN_Correos.md](BaseDeDatos/PLAN_Correos.md).

Por ahora todos los barberos realizan los mismos servicios.

## Organización del proyecto

Abrimos **Barberia.sln**, en la raíz. La web y sus bibliotecas usan .NET Framework 4.8; la API y sus pruebas usan .NET 10. Estos son los proyectos principales:

| Proyecto | Para qué lo usamos |
| --- | --- |
| Dominio | Contiene las clases del negocio. |
| Datos | Consulta y guarda en SQL Server usando objetos del dominio. |
| Web | Contiene las pantallas de Web Forms y el menú compartido en Site.Master. |
| Notificaciones | Prepara y envía los correos, y procesa la cola de WhatsApp. |
| Barberia.Api | API de ingreso y servicios. Ver su [README](Barberia.Api/README.md). |
| Barberia.Api.Tests | Pruebas automáticas de la API. |

Las herramientas de operación están en **Herramientas** y las comprobaciones de la web y los avisos, en **Pruebas**.

```mermaid
flowchart LR
    Web[Web: pantallas] --> Datos[Datos: consultas]
    Web --> Dominio[Dominio: clases]
    Web --> Notificaciones[Notificaciones: avisos]
    Notificaciones --> Datos
    Notificaciones --> Dominio
    Datos --> Dominio
    Datos --> SQL[(SQL Server: BarberiaDB)]
    Api[Barberia.Api] --> SQL
```

Las flechas entre proyectos representan referencias; las que llegan a SQL Server, consultas. No copiamos las clases dentro de Web: usamos las de Dominio y Datos.

## Clases y relaciones

```mermaid
classDiagram
    class Cliente {
        int Id
        string Nombre
        string Apellido
        string Telefono
    }
    class Barbero {
        int Id
        string Nombre
        string Apellido
    }
    class Servicio {
        int Id
        string Nombre
        decimal Precio
        int DuracionMinutos
    }
    class Turno {
        int Id
        DateTime FechaHora
        Cliente Cliente
        Barbero Barbero
        Servicio Servicio
        EstadoTurno Estado
    }
    class EstadoTurno {
        <<enumeration>>
        Pendiente
        Confirmado
        Cancelado
        Atendido
        NoAsistio
    }
    class ServicioDatos {
        List~Servicio~ ListarPorBarberia(int barberiaId)
    }
    Cliente "1" -- "0..*" Turno : reserva
    Barbero "1" -- "0..*" Turno : atiende
    Servicio "1" -- "0..*" Turno : se solicita en
    Turno ..> EstadoTurno : usa
    ServicioDatos ..> Servicio : devuelve una lista
```

Un cliente puede tener varios turnos, lo mismo que un barbero. Un servicio puede aparecer en muchas reservas. Cada turno tiene un solo cliente, barbero y servicio. `0..*` significa ninguno, uno o muchos.

EstadoTurno es una lista de opciones, no una entidad. Cada turno se guarda como Confirmado. Un turno confirmado y futuro se puede cancelar o reprogramar; todavía no hay una pantalla para marcarlo como Atendido o NoAsistio.

HorarioTrabajo se conversó para ampliar el diseño, pero todavía no tiene una clase en el código. En **Relaciones - App de Barberia.html** está marcado como propuesto.

## Cómo leemos los servicios

Servicios.aspx llama a ServicioDatos.ListarPorBarberia(). El método abre la conexión y ejecuta el SELECT con el identificador de la barbería. Por cada fila crea un Servicio y lo agrega a una lista. La pantalla recibe esa lista y muestra los servicios activos.

## Cómo ejecutarlo en cada computadora

### 1. Herramientas

Usar Visual Studio Community 2022 o posterior, con soporte para C# 10. En Visual Studio Installer deben estar las herramientas de **ASP.NET y desarrollo web** y las herramientas de destino de **.NET Framework 4.8**. Para la API hace falta el SDK de .NET 10. Para la base usamos SQL Server y Management Studio.

### 2. Traer los cambios

La rama compartida es **auxiliar**. Guarden y hagan commit de su trabajo antes de cambiar de rama. Hagan Fetch/Obtener, cambien a auxiliar y hagan Pull. Si recién clonan el repositorio, elijan esa rama.

Cierren la solución anterior y abran **Barberia.sln** desde la raíz. Deben aparecer los proyectos de la tabla anterior.

### 3. Preparar la base

En Management Studio, conéctense a su servidor, abran **BaseDeDatos/BarberiaDB.sql** y ejecuten el archivo completo.

Ese archivo crea BarberiaDB y la tabla Servicios si no existen. Carga ejemplos solamente si la tabla está vacía y no borra registros. La base no se descarga con Git: hay que prepararla en cada computadora.

Después siguen `02_ClientesYUsuarios.sql`, `BarberosTabla.sql`, `03_ActualizarServicios_Activo.sql`, `04_ActualizarClientes_Activo.sql` y `TurnosTabla.sql`, en ese orden.

**Falta un paso en el repositorio:** la tabla Barberias y la columna BarberiaId de clientes, cuentas, barberos y servicios se prepararon a mano y todavía no tienen script. Sin eso, los archivos `07` a `13` se detienen con un aviso y la web actual no funciona sobre una base nueva. Los archivos `05` y `06` son solo para el hosting.

### 4. Configurar la conexión

En **Web/Web.config** está:

```xml
<add name="BarberiaDB"
     connectionString="Server=.\SQLEXPRESS;Database=BarberiaDB;Integrated Security=True;"
     providerName="System.Data.SqlClient" />
```

`.\SQLEXPRESS` apunta a la instancia SQLEXPRESS local. Si usan otro servidor, reemplacen ese valor por el nombre que figura en Management Studio. Integrated Security usa la cuenta de Windows que ejecuta la aplicación.

Si cambian el servidor para su equipo, revisen ese cambio antes del commit para no subir un nombre personal como configuración de todos.

### 5. Compilar y probar

1. Clic derecho sobre **Web → Establecer como proyecto de inicio**.
2. **Compilar → Recompilar solución**.
3. Ejecutar con F5.
4. Entrar al enlace de una barbería, por ejemplo `/b/barberup`, y comprobar que en Servicios se vean los registros de la base.
5. Ingresar con una cuenta de cliente, reservar un turno y comprobar que aparezca en Mi cuenta.

Dominio y Datos son bibliotecas: no se ejecutan directamente. Si aparece ese aviso, revisen que Web sea el proyecto de inicio.

Compilar verifica el código. Para ver los servicios también tiene que estar disponible SQL Server y funcionar la conexión.

### 6. Pruebas automáticas

En cada pull request hacia auxiliar o master, GitHub Actions compila la API y ejecuta sus pruebas. **No compila la web**, porque Web Forms y .NET Framework 4.8 necesitan Windows: antes de integrar hay que recompilar la solución en Visual Studio.

Para ejecutar las mismas pruebas en la computadora:

```powershell
dotnet run --project Barberia.Api.Tests/Barberia.Api.Tests.csproj -c Release
```

## Para trabajar en equipo

Antes de empezar, traer los cambios de auxiliar. Antes de subir, guardar, compilar y revisar qué archivos entran al commit.

Las carpetas .vs, bin y obj están ignoradas porque son archivos locales o generados. Si hay conflictos al hacer Pull, revisarlos juntos antes de descartar cambios.
