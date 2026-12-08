using Barberia.Api.Dtos;

using Barberia.Api.Infraestructura;

namespace Barberia.Api.Servicios
{
    public class CatalogoServicios : ICatalogoServicios
    {
        private readonly ConsultaServiciosSql _consulta;

        public CatalogoServicios(ConsultaServiciosSql consulta)
        {
            _consulta = consulta;
        }

        public List<ServicioRespuesta> BuscarPorNombre(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
            {
                return Listar();
            }

            return _consulta.BuscarPorNombre(nombre.Trim());
        }

        public List<ServicioRespuesta> Listar()
        {
            return _consulta.ListarActivos();
        }

        public ServicioRespuesta? BuscarPorId(int id)
        {
            return _consulta.BuscarPorId(id);
        }

        public int Crear(CrearServicioSolicitud solicitud)
        {
            return _consulta.Crear(solicitud);
        }

        public bool Actualizar(int id, ActualizarServicioSolicitud solicitud)
        {
            return _consulta.Actualizar(id, solicitud);
        }

        public bool DarDeBaja(int id)
        {
            return _consulta.DarDeBaja(id);
        }


    }
}
