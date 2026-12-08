using Barberia.Api.Infraestructura;
using Barberia.Api.Seguridad;
using Barberia.Api.Modelos;

namespace Barberia.Api.Servicios
{
    public class ServicioAutenticacion : IServicioAutenticacion
    {
        private readonly ConsultaUsuariosSql _consultaUsuarios;
        private readonly IVerificadorContrasenas _verificador;

        public ServicioAutenticacion(
            ConsultaUsuariosSql consultaUsuarios,
            IVerificadorContrasenas verificador)
        {
            _consultaUsuarios = consultaUsuarios;
            _verificador = verificador;
        }

        public UsuarioAutenticacion? Autenticar (
            string email,
            string contrasena)
        {
            var usuario = _consultaUsuarios.BuscarPorEmail(email);

            if(usuario == null)
            {
                return null;

            }


            bool coincide = _verificador.Verificar(contrasena, usuario.PasswordHash);
                
            if(!coincide)
            {
                return null;
            }

            return usuario;

        }




    }
}
