using System.Web;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia.Seguridad
{
    public static class SesionBarberia
    {
        // La sesión identifica la cuenta; SQL confirma sus permisos actuales.
        public static Usuario Validar(HttpContext contexto)
        {
            var sesion = contexto.Session;
            if (sesion["PerfilUsuario"] == null) return null;
            if (!(sesion["PerfilUsuario"] is PerfilUsuario perfil)
                || !(sesion["UsuarioId"] is int usuarioId) || usuarioId <= 0
                || !(sesion["BarberiaId"] is int barberiaId) || barberiaId <= 0)
                throw new HttpException(403, "La sesión no tiene una barbería válida. Volvé a ingresar.");

            var cuenta = new UsuarioDatos().BuscarPorId(usuarioId, barberiaId);
            if (cuenta == null || cuenta.Perfil != perfil
                || !(sesion["VersionCredenciales"] is int version) || version != cuenta.VersionCredenciales
                || (perfil == PerfilUsuario.Cliente
                    && (!(sesion["Cliente"] is Cliente cliente) || cliente.Id != cuenta.ClienteId)))
            {
                sesion.Clear();
                throw new HttpException(403, "La cuenta o sus permisos cambiaron. Volvé a ingresar.");
            }
            if (cuenta.Cliente != null)
            {
                sesion["Cliente"] = cuenta.Cliente;
                sesion["ClienteId"] = cuenta.Cliente.Id;
            }
            else
            {
                sesion.Remove("Cliente");
                sesion.Remove("ClienteId");
            }
            return cuenta;
        }
    }
}
