using Barberia.Api.Dtos;

namespace Barberia.Api.Servicios
{
    public interface ICatalogoServicios
    {
        List<ServicioRespuesta> Listar();

        List<ServicioRespuesta> BuscarPorNombre(string? nombre);

        ServicioRespuesta? BuscarPorId(int id);

        int Crear(CrearServicioSolicitud solicitud);

        bool Actualizar(int id, ActualizarServicioSolicitud solicitud);
        bool DarDeBaja(int id);
    }
}
