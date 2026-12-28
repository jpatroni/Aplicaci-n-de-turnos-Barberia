using Barberia.Api.Infraestructura;
using Barberia.Api.Seguridad;
using Barberia.Api.Modelos;

namespace Barberia.Api.Servicios
{
    public class ServicioAutenticacion : IServicioAutenticacion
    {
        private readonly IConsultaUsuarios _consultaUsuarios;
        private readonly IVerificadorContrasenas _verificador;

        public ServicioAutenticacion(
            IConsultaUsuarios consultaUsuarios,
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

            if (usuario.Id <= 0 || RolesUsuario.Obtener(usuario.Perfil) == null
                || (usuario.Perfil == 4 ? usuario.BarberiaId.HasValue : usuario.BarberiaId is not > 0))
                return null;

            return usuario;

        }




    }
}
