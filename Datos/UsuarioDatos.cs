using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public class UsuarioDatos
    {
        internal const string SqlCuentaHabilitada = @"
            SELECT u.Id, u.EmailAcceso, u.Perfil, u.BarberiaId, u.ClienteId, u.PasswordHash, u.VersionCredenciales
            FROM dbo.Usuarios u
            LEFT JOIN dbo.Clientes c ON c.Id = u.ClienteId AND c.BarberiaId = u.BarberiaId
            LEFT JOIN dbo.Barberias b ON b.Id = u.BarberiaId
            WHERE (
                (u.Perfil = 4 AND u.BarberiaId IS NULL AND u.ClienteId IS NULL)
                OR (u.Perfil IN (1, 2, 3) AND u.BarberiaId > 0 AND b.Activo = 1)
            ) AND (
                (u.Perfil = 1 AND c.Activo = 1)
                OR (u.Perfil IN (2, 3, 4) AND u.ClienteId IS NULL)
            )";

        public Usuario BuscarPorEmail(string email)
        {
            Usuario usuario;
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(SqlCuentaHabilitada + " AND u.EmailAcceso = @Email;", conexion))
            {
                comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                    usuario = lector.Read() ? LeerUsuario(lector) : null;
            }
            return CompletarCliente(usuario);
        }

        public Usuario BuscarPorId(int usuarioId, int barberiaId)
        {
            if (usuarioId <= 0 || barberiaId <= 0) return null;
            Usuario usuario;
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(
                SqlCuentaHabilitada + " AND u.Id = @Id AND u.BarberiaId = @BarberiaId;", conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                    usuario = lector.Read() ? LeerUsuario(lector) : null;
            }
            return CompletarCliente(usuario);
        }

        public Usuario BuscarTotalManagerPorId(int usuarioId)
        {
            if (usuarioId <= 0) return null;
            const string sql = @"SELECT Id,EmailAcceso,Perfil,BarberiaId,ClienteId,PasswordHash,VersionCredenciales
                FROM dbo.Usuarios WHERE Id=@Id AND Perfil=4 AND BarberiaId IS NULL AND ClienteId IS NULL;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = usuarioId;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                    return lector.Read() ? LeerUsuario(lector) : null;
            }
        }

        private Usuario CompletarCliente(Usuario usuario)
        {
            if (usuario != null && usuario.ClienteId.HasValue)
            {
                usuario.Cliente = new ClienteDatos().BuscarPorId(
                    usuario.ClienteId.Value, usuario.BarberiaId.Value);
                if (usuario.Cliente == null || !usuario.Cliente.Activo)
                    return null;
            }
            return usuario;
        }

        private Usuario LeerUsuario(SqlDataReader lector)
        {
            return new Usuario
            {
                Id = (int)lector["Id"],
                VersionCredenciales = (int)lector["VersionCredenciales"],
                EmailAcceso = (string)lector["EmailAcceso"],
                Perfil = (PerfilUsuario)(int)lector["Perfil"],
                BarberiaId = lector["BarberiaId"] == System.DBNull.Value ? (int?)null : (int)lector["BarberiaId"],
                ClienteId = lector["ClienteId"] == System.DBNull.Value ? (int?)null : (int)lector["ClienteId"],
                PasswordHash = (string)lector["PasswordHash"]
            };
        }
    }
}
