using Barberia.Api.Dtos;
using Barberia.Api.Modelos;
using Barberia.Api.Seguridad;
using Barberia.Api.Servicios;

namespace Barberia.Api.Tests;

// Datos en memoria del servidor de pruebas; nunca se registran en la API normal.
public sealed class CuentasDePrueba : IConsultaUsuarios
{
    private readonly Dictionary<int, UsuarioAutenticacion> _cuentas = new()
    {
        [1] = Cuenta(1, "cliente@example.com", 1, 1),
        [2] = Cuenta(2, "admin@example.com", 2, 1),
        [3] = Cuenta(3, "recepcion@example.com", 3, 1),
        [4] = Cuenta(4, "totalmanager@example.com", 4, null),
        [10] = Cuenta(10, "cliente-b@example.com", 1, 2),
        [20] = Cuenta(20, "admin-b@example.com", 2, 2),
        [30] = Cuenta(30, "recepcion-b@example.com", 3, 2)
    };
    private readonly HashSet<int> _cuentasInactivas = [];
    private readonly HashSet<int> _barberiasInactivas = [];

    public UsuarioAutenticacion Obtener(int id) => _cuentas[id];
    public void Desactivar(int id) => _cuentasInactivas.Add(id);
    public void DesactivarBarberia(int id) => _barberiasInactivas.Add(id);

    public UsuarioAutenticacion? BuscarPorEmail(string email) => CopiarHabilitada(
        _cuentas.Values.SingleOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));

    public UsuarioAutenticacion? BuscarPorId(int usuarioId, int barberiaId)
    {
        var cuenta = _cuentas.GetValueOrDefault(usuarioId);
        return barberiaId > 0 && cuenta?.BarberiaId == barberiaId ? CopiarHabilitada(cuenta) : null;
    }

    private UsuarioAutenticacion? CopiarHabilitada(UsuarioAutenticacion? cuenta)
    {
        if (cuenta == null || _cuentasInactivas.Contains(cuenta.Id)
            || (cuenta.BarberiaId is int id && _barberiasInactivas.Contains(id)))
            return null;
        var copia = Cuenta(cuenta.Id, cuenta.Email, cuenta.Perfil, cuenta.BarberiaId);
        copia.VersionCredenciales = cuenta.VersionCredenciales;
        return copia;
    }

    private static UsuarioAutenticacion Cuenta(int id, string email, int perfil, int? barberiaId) => new()
    {
        Id = id, Email = email, Perfil = perfil, BarberiaId = barberiaId,
        PasswordHash = "HASH_INTERNO_QUE_NO_DEBE_SALIR"
    };
}

public sealed class VerificadorDePrueba : IVerificadorContrasenas
{
    public bool Verificar(string contrasena, string hashGuardado) =>
        contrasena == "ClaveDePrueba" && hashGuardado == "HASH_INTERNO_QUE_NO_DEBE_SALIR";
}

public sealed class AlmacenCatalogoDePrueba
{
    public Dictionary<int, (int BarberiaId, ServicioRespuesta Servicio)> Servicios { get; } = new()
    {
        [1] = (1, new ServicioRespuesta { Id = 1, Nombre = "Servicio de prueba", Precio = 10000, DuracionMinutos = 30 }),
        [2] = (2, new ServicioRespuesta { Id = 2, Nombre = "Servicio de otro local", Precio = 15000, DuracionMinutos = 30 })
    };
}

public sealed class CatalogoDePrueba(AlmacenCatalogoDePrueba almacen, ContextoBarberia contexto) : ICatalogoServicios
{
    public List<ServicioRespuesta> Listar() => almacen.Servicios.Values
        .Where(s => s.BarberiaId == contexto.BarberiaId).Select(s => s.Servicio).ToList();

    public List<ServicioRespuesta> BuscarPorNombre(string? nombre) =>
        string.IsNullOrWhiteSpace(nombre) ? Listar() : Listar()
            .Where(s => s.Nombre.Contains(nombre, StringComparison.OrdinalIgnoreCase)).ToList();

    public ServicioRespuesta? BuscarPorId(int id) => almacen.Servicios.TryGetValue(id, out var fila)
        && fila.BarberiaId == contexto.BarberiaId ? fila.Servicio : null;

    public int Crear(CrearServicioSolicitud solicitud)
    {
        int id = almacen.Servicios.Keys.DefaultIfEmpty(0).Max() + 1;
        almacen.Servicios[id] = (contexto.BarberiaId, new ServicioRespuesta
        {
            Id = id, Nombre = solicitud.Nombre,
            Precio = solicitud.Precio, DuracionMinutos = solicitud.DuracionMinutos
        });
        return id;
    }

    public bool Actualizar(int id, ActualizarServicioSolicitud solicitud)
    {
        var servicio = BuscarPorId(id);
        if (servicio == null) return false;
        servicio.Nombre = solicitud.Nombre;
        servicio.Precio = solicitud.Precio;
        servicio.DuracionMinutos = solicitud.DuracionMinutos;
        return true;
    }

    public bool DarDeBaja(int id) => BuscarPorId(id) != null && almacen.Servicios.Remove(id);
}
