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


        public List<ServicioRespuesta> ListarActivos()
        {
            var servicios = new List<ServicioRespuesta>();

            using var conexion = _conexionSql.CrearConexion();
            using var comando = new SqlCommand(SqlListarActivos, conexion);

            conexion.Open();

            using var lector = comando.ExecuteReader();

            while (lector.Read())
            {
                servicios.Add(new ServicioRespuesta
                {
                    Id = (int)lector["Id"],
                    Nombre = (string)lector["Nombre"],
                    Precio = (decimal)lector["Precio"],
                    DuracionMinutos = (int)lector["DuracionMinutos"]
                });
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

            return new ServicioRespuesta
            {
                Id = (int)lector["Id"],
                Nombre = (string)lector["Nombre"],
                Precio = (decimal)lector["Precio"],
                DuracionMinutos = (int)lector["DuracionMinutos"]
            };
        }

    }
}
