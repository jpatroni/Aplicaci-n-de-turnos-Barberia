using Barberia.Api.Modelos;

namespace Barberia.Api.Servicios;

public interface IConsultaUsuarios
{
    UsuarioAutenticacion? BuscarPorEmail(string email);
    UsuarioAutenticacion? BuscarPorId(int usuarioId, int barberiaId);
}
