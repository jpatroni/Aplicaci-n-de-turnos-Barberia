using Barberia.Api.Dtos;
using Microsoft.Data.SqlClient;
using Barberia.Api.Seguridad;




namespace Barberia.Api.Infraestructura

{
    public class ConsultaServiciosSql
    {
        private readonly ConexionSql _conexionSql;
        private readonly ContextoBarberia _contexto;

        public ConsultaServiciosSql(ConexionSql conexionSql, ContextoBarberia contexto)
        {
            _conexionSql = conexionSql;
            _contexto = contexto;
        }

        private const string SqlListarActivos = @"
    SELECT s.Id, s.Nombre, s.Precio, s.DuracionMinutos
    FROM dbo.Servicios s
    INNER JOIN dbo.Barberias b ON b.Id = s.BarberiaId AND b.Activo = 1
    WHERE s.BarberiaId = @BarberiaId AND s.Activo = 1
    ORDER BY s.Nombre, s.Id;";

        private const string SqlBuscarPorId = @"
    SELECT s.Id, s.Nombre, s.Precio, s.DuracionMinutos
    FROM dbo.Servicios s
    INNER JOIN dbo.Barberias b ON b.Id = s.BarberiaId AND b.Activo = 1
    WHERE s.Id = @Id AND s.BarberiaId = @BarberiaId
      AND s.Activo = 1;";

        private const string SqlBuscarPorNombre = @"
    SELECT s.Id, s.Nombre, s.Precio, s.DuracionMinutos
    FROM dbo.Servicios s
    INNER JOIN dbo.Barberias b ON b.Id = s.BarberiaId AND b.Activo = 1
    WHERE s.BarberiaId = @BarberiaId AND s.Activo = 1
      AND s.Nombre LIKE @Nombre
    ORDER BY s.Nombre, s.Id;";

        private const string SqlCrear = @"
INSERT INTO dbo.Servicios
(BarberiaId, Nombre, Precio, DuracionMinutos, Activo)
OUTPUT INSERTED.Id
SELECT b.Id, @Nombre, @Precio, @DuracionMinutos, 1
FROM dbo.Barberias b
WHERE b.Id = @BarberiaId AND b.Activo = 1;";

        //consulta de update
        private const string SqlActualizar = @" 
    UPDATE s
    SET Nombre = @Nombre,
        Precio = @Precio,
        DuracionMinutos = @DuracionMinutos
    FROM dbo.Servicios s
    INNER JOIN dbo.Barberias b ON b.Id = s.BarberiaId AND b.Activo = 1
    WHERE s.Id = @Id AND s.BarberiaId = @BarberiaId
      AND s.Activo = 1;";

        private const string SqlDarDeBaja = @"
    UPDATE s
    SET Activo = 0
    FROM dbo.Servicios s
    INNER JOIN dbo.Barberias b ON b.Id = s.BarberiaId AND b.Activo = 1
    WHERE s.Id = @Id AND s.BarberiaId = @BarberiaId
      AND s.Activo = 1;";


        public List<ServicioRespuesta> ListarActivos()
        {
            var servicios = new List<ServicioRespuesta>();

            using var conexion = _conexionSql.CrearConexion();
            using var comando = CrearComando(SqlListarActivos, conexion);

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
            using var comando = CrearComando(SqlBuscarPorId, conexion);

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
            using var comando = CrearComando(SqlBuscarPorNombre, conexion);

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
            using var comando = CrearComando(SqlCrear, conexion);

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
            using var comando = CrearComando(SqlActualizar, conexion);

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
            using var comando = CrearComando(SqlDarDeBaja, conexion);

            comando.Parameters
                .Add("@Id", System.Data.SqlDbType.Int)
                .Value = id;

            conexion.Open();

            return comando.ExecuteNonQuery() > 0;
        }



        private SqlCommand CrearComando(string sql, SqlConnection conexion)
        {
            int barberiaId = _contexto.BarberiaId;
            var comando = new SqlCommand(sql, conexion);
            comando.Parameters.Add("@BarberiaId", System.Data.SqlDbType.Int).Value = barberiaId;
            return comando;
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
