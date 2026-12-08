using Barberia.Api.Modelos;
using Microsoft.Data.SqlClient;

namespace Barberia.Api.Infraestructura
{
    public class ConsultaUsuariosSql
    {
        private readonly ConexionSql _conexionSql;

        public ConsultaUsuariosSql(ConexionSql conexionSql)
        {
            _conexionSql = conexionSql;
        }

        private const string SqlBuscarPorEmail = @"
            SELECT u.Id,
                   u.EmailAcceso,
                   u.Perfil,
                   u.PasswordHash
            FROM dbo.Usuarios AS u
            LEFT JOIN dbo.Clientes AS c ON c.Id = u.ClienteId
            WHERE u.EmailAcceso = @Email
              AND (u.ClienteId IS NULL OR c.Activo = 1);";


        public UsuarioAutenticacion? BuscarPorEmail(string email)
        {
            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlBuscarPorEmail, conexion);

            comando.Parameters
                .Add("@Email", System.Data.SqlDbType.NVarChar, 254)
                .Value = email.Trim();

            conexion.Open();

            using var lector = comando.ExecuteReader();

            if (!lector.Read())
            {
                return null;
            }

            return LeerUsuario(lector);
        }

        private UsuarioAutenticacion LeerUsuario(SqlDataReader lector)
        {
            return new UsuarioAutenticacion
            {
                Id = (int)lector["Id"],
                Email = (string)lector["EmailAcceso"],
                Perfil = (int)lector["Perfil"],
                PasswordHash = (string)lector["PasswordHash"]
            };
        }

    }
}