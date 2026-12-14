using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public class UsuarioDatos
    {
        public Usuario BuscarPorEmail(string email)
        {
            const string sql = @"
                SELECT
                    u.Id,
                    u.EmailAcceso,
                    u.Perfil,
                    u.BarberiaId,
                    u.ClienteId,
                    u.PasswordHash
                FROM dbo.Usuarios AS u
                LEFT JOIN dbo.Clientes AS c ON c.Id = u.ClienteId AND c.BarberiaId = u.BarberiaId
                LEFT JOIN dbo.Barberias AS b ON b.Id = u.BarberiaId
                WHERE u.EmailAcceso = @Email
                  AND (
                      (u.Perfil = 4 AND u.BarberiaId IS NULL AND u.ClienteId IS NULL)
                      OR (u.Perfil IN (1, 2, 3) AND b.Activo = 1)
                  )
                  AND (
                      (u.Perfil = 1 AND c.Activo = 1)
                      OR (u.Perfil IN (2, 3, 4) AND u.ClienteId IS NULL)
                  );";

            Usuario usuario = null;

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email;

                conexion.Open();

                using (var lector = comando.ExecuteReader())
                {
                    if (lector.Read())
                    {
                        usuario = LeerUsuario(lector);
                    }
                }
            }

            // Si el Usuario es un Cliente buscamos sus datos utilizando ClienteDatos.
            if (usuario != null && usuario.ClienteId.HasValue)
            {
                ClienteDatos clienteDatos = new ClienteDatos();

                usuario.Cliente = clienteDatos.BuscarPorId(
                    usuario.ClienteId.Value, usuario.BarberiaId.Value
                );

                if (usuario.Cliente == null || !usuario.Cliente.Activo)
                    return null;
            }

            return usuario;
        }

        // Convierte la fila encontrada en un objeto Usuario.
        private Usuario LeerUsuario(SqlDataReader lector)
        {
            return new Usuario
            {
                Id = (int)lector["Id"],
                EmailAcceso = (string)lector["EmailAcceso"],
                Perfil = (PerfilUsuario)(int)lector["Perfil"],
                BarberiaId = lector["BarberiaId"] == System.DBNull.Value
                ? (int?)null
                    : (int)lector["BarberiaId"],
                ClienteId = lector["ClienteId"] == System.DBNull.Value
                    ? (int?)null
                    : (int)lector["ClienteId"],
                PasswordHash = (string)lector["PasswordHash"]
            };
        }
    }
}
