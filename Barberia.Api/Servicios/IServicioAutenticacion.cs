using Barberia.Api.Modelos;

namespace Barberia.Api.Servicios
{
    public interface IServicioAutenticacion
    {
        UsuarioAutenticacion? Autenticar(string email, string contrasena);
    }
}
