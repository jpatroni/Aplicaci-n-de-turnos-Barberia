using Barberia.Api.Dtos;

namespace Barberia.Api.Servicios
{
    public class CatalogoServicios : ICatalogoServicios
    {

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
            return new List<ServicioRespuesta>
            {
                new ServicioRespuesta
                {
                    Id = 1,
                    Nombre = "Corte de pelo",
                    Precio = 10000m,
                    DuracionMinutos = 30
                },
                new ServicioRespuesta
                {
                    Id = 2,
                    Nombre = "Corte de barba",
                    Precio = 15000m,
                    DuracionMinutos = 30
                }
            };
        }

        public ServicioRespuesta? BuscarPorId(int id)
        {
            return Listar().FirstOrDefault(s => s.Id == id);
        }



    }
}