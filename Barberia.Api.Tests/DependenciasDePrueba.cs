using Barberia.Api.Dtos;
using Barberia.Api.Modelos;
using Barberia.Api.Servicios;

namespace Barberia.Api.Tests;

// Estas cuentas y servicios existen solamente en memoria durante las pruebas.
public class AutenticacionDePrueba : IServicioAutenticacion
{
    public UsuarioAutenticacion? Autenticar(string email, string contrasena)
    {
        if (contrasena != "ClaveDePrueba") return null;

        int perfil = email switch
        {
            "admin@example.com" => 2,
            "cliente@example.com" => 1,
            "recepcion@example.com" => 3,
            _ => 0
        };

        return perfil == 0 ? null : new UsuarioAutenticacion
        {
            Id = perfil,
            Email = email,
            Perfil = perfil,
            PasswordHash = "HASH_INTERNO_QUE_NO_DEBE_SALIR"
        };
    }
}

public class CatalogoDePrueba : ICatalogoServicios
{
    private readonly Dictionary<int, ServicioRespuesta> _servicios = new()
    {
        [1] = new ServicioRespuesta
        {
            Id = 1, Nombre = "Servicio de prueba", Precio = 10000, DuracionMinutos = 30
        }
    };

    public List<ServicioRespuesta> Listar() => _servicios.Values.ToList();

    public List<ServicioRespuesta> BuscarPorNombre(string? nombre) =>
        string.IsNullOrWhiteSpace(nombre) ? Listar() : Listar()
            .Where(s => s.Nombre.Contains(nombre, StringComparison.OrdinalIgnoreCase)).ToList();

    public ServicioRespuesta? BuscarPorId(int id) => _servicios.GetValueOrDefault(id);

    public int Crear(CrearServicioSolicitud solicitud)
    {
        int id = _servicios.Keys.Max() + 1;
        _servicios[id] = new ServicioRespuesta
        {
            Id = id, Nombre = solicitud.Nombre,
            Precio = solicitud.Precio, DuracionMinutos = solicitud.DuracionMinutos
        };
        return id;
    }

    public bool Actualizar(int id, ActualizarServicioSolicitud solicitud)
    {
        if (!_servicios.TryGetValue(id, out var servicio)) return false;
        servicio.Nombre = solicitud.Nombre;
        servicio.Precio = solicitud.Precio;
        servicio.DuracionMinutos = solicitud.DuracionMinutos;
        return true;
    }

    public bool DarDeBaja(int id) => _servicios.Remove(id);
}
