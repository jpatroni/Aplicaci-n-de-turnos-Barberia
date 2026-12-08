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

        //consulta de update
        private const string SqlActualizar = @" 
    UPDATE dbo.Servicios
    SET Nombre = @Nombre,
        Precio = @Precio,
        DuracionMinutos = @DuracionMinutos
    WHERE Id = @Id
      AND Activo = 1;";

        private const string SqlDarDeBaja = @"
    UPDATE dbo.Servicios
    SET Activo = 0
    WHERE Id = @Id
      AND Activo = 1;";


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

            AgregarParametrosServicio(
       comando,
       solicitud.Nombre,
       solicitud.Precio,
       solicitud.DuracionMinutos);

            conexion.Open();

            return Convert.ToInt32(comando.ExecuteScalar());
        }

        public bool Actualizar(int id, ActualizarServicioSolicitud solicitud)
        {
            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlActualizar, conexion);

            AgregarParametrosServicio(
                comando,
                solicitud.Nombre,
                solicitud.Precio,
                solicitud.DuracionMinutos);

            comando.Parameters
                .Add("@Id", System.Data.SqlDbType.Int)
                .Value = id;

            conexion.Open();

            return comando.ExecuteNonQuery() > 0;



        }

        public bool DarDeBaja(int id)
        {
            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlDarDeBaja, conexion);

            comando.Parameters
                .Add("@Id", System.Data.SqlDbType.Int)
                .Value = id;

            conexion.Open();

            return comando.ExecuteNonQuery() > 0;
        }



        private void AgregarParametrosServicio(
    SqlCommand comando,
    string nombre,
    decimal precio,
    int duracionMinutos)
        {
            comando.Parameters
                .Add("@Nombre", System.Data.SqlDbType.NVarChar, 100)
                .Value = nombre.Trim();

            var parametroPrecio = comando.Parameters
                .Add("@Precio", System.Data.SqlDbType.Decimal);

            parametroPrecio.Precision = 10;
            parametroPrecio.Scale = 2;
            parametroPrecio.Value = precio;

            comando.Parameters
                .Add("@DuracionMinutos", System.Data.SqlDbType.Int)
                .Value = duracionMinutos;
        }

    }
}
