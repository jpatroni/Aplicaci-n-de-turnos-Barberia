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
            var servicios = Listar();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                return servicios;
            }

            return servicios
                .Where(s => s.Nombre.Contains(
                    nombre,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<ServicioRespuesta> Listar()
        {
            return _consulta.ListarActivos();
        }

        public ServicioRespuesta? BuscarPorId(int id)
        {
            return Listar().FirstOrDefault(s => s.Id == id);
        }



    }
}
