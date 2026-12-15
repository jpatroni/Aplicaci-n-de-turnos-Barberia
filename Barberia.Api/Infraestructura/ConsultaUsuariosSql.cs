using Barberia.Api.Modelos;
using Microsoft.Data.SqlClient;
using Barberia.Api.Servicios;

namespace Barberia.Api.Infraestructura
{
    public class ConsultaUsuariosSql : IConsultaUsuarios
    {
        private readonly ConexionSql _conexionSql;

        public ConsultaUsuariosSql(ConexionSql conexionSql)
        {
            _conexionSql = conexionSql;
        }

        private const string SqlCuentaHabilitada = @"
            SELECT u.Id,
                   u.EmailAcceso,
                   u.Perfil,
                   u.BarberiaId,
                   u.PasswordHash,
                   u.VersionCredenciales
            FROM dbo.Usuarios AS u
            LEFT JOIN dbo.Clientes AS c ON c.Id = u.ClienteId AND c.BarberiaId = u.BarberiaId
            LEFT JOIN dbo.Barberias AS b ON b.Id = u.BarberiaId
            WHERE (
                (u.Perfil = 4 AND u.BarberiaId IS NULL AND u.ClienteId IS NULL)
                OR (u.Perfil IN (1, 2, 3) AND u.BarberiaId > 0 AND b.Activo = 1)
            ) AND (
                (u.Perfil = 1 AND c.Activo = 1)
                OR (u.Perfil IN (2, 3, 4) AND u.ClienteId IS NULL)
            )";


        public UsuarioAutenticacion? BuscarPorEmail(string email)
        {
            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlCuentaHabilitada + " AND u.EmailAcceso = @Email;", conexion);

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

        public UsuarioAutenticacion? BuscarPorId(int usuarioId, int barberiaId)
        {
            if (usuarioId <= 0 || barberiaId <= 0)
                return null;

            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(
                SqlCuentaHabilitada + " AND u.Id = @Id AND u.BarberiaId = @BarberiaId;", conexion);
            comando.Parameters.Add("@Id", System.Data.SqlDbType.Int).Value = usuarioId;
            comando.Parameters.Add("@BarberiaId", System.Data.SqlDbType.Int).Value = barberiaId;
            conexion.Open();
            using var lector = comando.ExecuteReader();
            return lector.Read() ? LeerUsuario(lector) : null;
        }

        private UsuarioAutenticacion LeerUsuario(SqlDataReader lector)
        {
            return new UsuarioAutenticacion
            {
                Id = (int)lector["Id"],
                VersionCredenciales = (int)lector["VersionCredenciales"],
                Email = (string)lector["EmailAcceso"],
                Perfil = (int)lector["Perfil"],
                BarberiaId = lector["BarberiaId"] == DBNull.Value ? null : (int)lector["BarberiaId"],
                PasswordHash = (string)lector["PasswordHash"]
            };
        }

    }
}
