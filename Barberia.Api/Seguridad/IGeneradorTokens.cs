using Barberia.Api.Modelos;

namespace Barberia.Api.Seguridad
{
    public interface IGeneradorTokens
    {
        string Generar(UsuarioAutenticacion usuario);
    }
}