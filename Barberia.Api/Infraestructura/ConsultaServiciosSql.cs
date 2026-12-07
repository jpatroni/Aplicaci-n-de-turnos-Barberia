using Barberia.Api.Dtos;
using Microsoft.Data.SqlClient;




namespace Barberia.Api.Infraestructura

{
    public class ConsultaServiciosSql
    {
        private readonly ConexionSql _conexionSql;

        public ConsultaServiciosSql(ConexionSql conexionSql)
        {
            _conexionSql = conexionSql;
        }

        private const string SqlListarActivos = @"
    SELECT Id, Nombre, Precio, DuracionMinutos
    FROM dbo.Servicios
    WHERE Activo = 1
    ORDER BY Nombre;";

        private const string SqlBuscarPorId = @"
    SELECT Id, Nombre, Precio, DuracionMinutos
    FROM dbo.Servicios
    WHERE Id = @Id
      AND Activo = 1;";

        private const string SqlBuscarPorNombre = @"
    SELECT Id, Nombre, Precio, DuracionMinutos
    FROM dbo.Servicios
    WHERE Activo = 1
      AND Nombre LIKE @Nombre
    ORDER BY Nombre;";

        private const string SqlCrear = @"
INSERT INTO dbo.Servicios
(Nombre, Precio, DuracionMinutos, Activo)
OUTPUT INSERTED.Id
VALUES
(@Nombre, @Precio, @DuracionMinutos, 1);";

        public List<ServicioRespuesta> ListarActivos()
        {
            var servicios = new List<ServicioRespuesta>();

            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlListarActivos, conexion);

            conexion.Open();

            using var lector = comando.ExecuteReader();

            while (lector.Read())
            {
                servicios.Add(LeerServicio(lector));
            }

            return servicios;
        }

        public ServicioRespuesta? BuscarPorId(int id)
        {
            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlBuscarPorId, conexion);

            comando.Parameters.Add("@Id", System.Data.SqlDbType.Int).Value = id;

            conexion.Open();

            using var lector = comando.ExecuteReader();

            if (!lector.Read())
            {
                return null;
            }

            return LeerServicio(lector);
        }


        public List<ServicioRespuesta> BuscarPorNombre(string nombre)
        {
            var servicios = new List<ServicioRespuesta>();

            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlBuscarPorNombre, conexion);

            comando.Parameters
                .Add("@Nombre", System.Data.SqlDbType.NVarChar, -1)
                .Value = "%" + nombre + "%";

            conexion.Open();

            using var lector = comando.ExecuteReader();

            while (lector.Read())
            {
                servicios.Add(LeerServicio(lector));
            }

            return servicios;
        }

        private ServicioRespuesta LeerServicio(SqlDataReader lector)
        {
            return new ServicioRespuesta
            {
                Id = (int)lector["Id"],
                Nombre = (string)lector["Nombre"],
                Precio = (decimal)lector["Precio"],
                DuracionMinutos = (int)lector["DuracionMinutos"]
            };
        }

        public int Crear(CrearServicioSolicitud solicitud)
        {
            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlCrear, conexion);

            AgregarParametrosCreacion(comando, solicitud);

            conexion.Open();

            return Convert.ToInt32(comando.ExecuteScalar());
        }

        private void AgregarParametrosCreacion(
            SqlCommand comando,
            CrearServicioSolicitud solicitud)
        {
            comando.Parameters
                .Add("@Nombre", System.Data.SqlDbType.NVarChar, 100)
                .Value = solicitud.Nombre.Trim();

            var precio = comando.Parameters
                .Add("@Precio", System.Data.SqlDbType.Decimal);

            precio.Precision = 10;
            precio.Scale = 2;
            precio.Value = solicitud.Precio;

            comando.Parameters
                .Add("@DuracionMinutos", System.Data.SqlDbType.Int)
                .Value = solicitud.DuracionMinutos;
        }

    }
}
