using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public class ClienteDatos
    {
        public List<Cliente> Buscar(string texto)
        {
            // Acá guardo en memoria los clientes que leo de SQL Server.
            List<Cliente> clientes = new List<Cliente>();

            const string sql = @"
                SELECT Id, BarberiaId, Nombre, Apellido, Telefono, Email, Activo
                FROM dbo.Clientes
                WHERE @Texto = N''
                   OR CHARINDEX(@Texto, Nombre) > 0
                   OR CHARINDEX(@Texto, Apellido) > 0
                   OR CHARINDEX(@Texto, Telefono) > 0
                ORDER BY Apellido, Nombre, Id;";

            // Busco la conexión en Web.config usando el método compartido.
            // Así me ahorro escribir la búsqueda de la configuración cada vez.
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();

                using (var comando = new SqlCommand(sql, conexion))
                {
                    comando.Parameters.Add("@Texto", SqlDbType.NVarChar, 100).Value =
                        (texto ?? string.Empty).Trim();

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            Cliente cliente = LeerCliente(lector);
                            clientes.Add(cliente);
                        }
                    }
                }
            }

            return clientes;
        }

        public List<Cliente> Buscar(string texto, int barberiaId)
        {
            if (barberiaId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(barberiaId));

            const string sql = @"
        SELECT Id, BarberiaId, Nombre, Apellido, Telefono, Email, Activo
        FROM dbo.Clientes
        WHERE BarberiaId = @BarberiaId
          AND (
              @Texto = N''
              OR CHARINDEX(@Texto, Nombre) > 0
              OR CHARINDEX(@Texto, Apellido) > 0
              OR CHARINDEX(@Texto, Telefono) > 0
          )
        ORDER BY Apellido, Nombre, Id;";

            var clientes = new List<Cliente>();

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int)
                    .Value = barberiaId;

                comando.Parameters.Add("@Texto", SqlDbType.NVarChar, 100)
                    .Value = (texto ?? string.Empty).Trim();

                conexion.Open();

                using (var lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                        clientes.Add(LeerCliente(lector));
                }
            }

            return clientes;
        }

        public List<Cliente> Listar()
        {
            return Buscar(string.Empty);
        }

        // El autocompletado consulta solo diez fichas activas, sin cargar todos los clientes.
        public List<Cliente> BuscarSugerencias(string texto, int barberiaId)
        {
            if (barberiaId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(barberiaId));

            var clientes = new List<Cliente>();
            texto = (texto ?? string.Empty).Trim();

            if (texto.Length == 0 || texto.Length > 100)
                return clientes;

            const string sql = @"
        SELECT TOP (10) Id, BarberiaId, Nombre, Apellido,
               Telefono, Email, Activo
        FROM dbo.Clientes
        WHERE BarberiaId = @BarberiaId
          AND Activo = 1
          AND (
              CHARINDEX(@Texto, Nombre) > 0
              OR CHARINDEX(@Texto, Apellido) > 0
              OR CHARINDEX(@Texto, Telefono) > 0
          )
        ORDER BY Apellido, Nombre, Id;";

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Texto", SqlDbType.NVarChar, 100)
                    .Value = texto;

                comando.Parameters.Add("@BarberiaId", SqlDbType.Int)
                    .Value = barberiaId;

                conexion.Open();

                using (var lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                        clientes.Add(LeerCliente(lector));
                }
            }

            return clientes;
        }

        // Busca una ficha de cliente por su identificador.
        public Cliente BuscarPorId(int id)
        {
            const string sql = @"
                SELECT Id, BarberiaId, Nombre, Apellido, Telefono, Email, Activo
                FROM dbo.Clientes
                WHERE Id = @Id;";

            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();

                using (var comando = new SqlCommand(sql, conexion))
                {
                    // Si recibimos el número 7, @Id toma el valor 7.
                    comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    using (var lector = comando.ExecuteReader())
                    {
                        if (lector.Read())
                        {
                            return LeerCliente(lector);
                        }

                        // No existe una ficha con ese Id.
                        return null;
                    }
                }
            }
        }

        public Cliente BuscarPorId(int id, int barberiaId)
        {
            if (barberiaId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(barberiaId));

            const string sql = @"
        SELECT Id, BarberiaId, Nombre, Apellido, Telefono, Email, Activo
        FROM dbo.Clientes
        WHERE Id = @Id
          AND BarberiaId = @BarberiaId;";

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                comando.Parameters.Add("@BarberiaId", SqlDbType.Int)
                    .Value = barberiaId;

                conexion.Open();

                using (var lector = comando.ExecuteReader())
                {
                    return lector.Read() ? LeerCliente(lector) : null;
                }
            }
        }

        // Actualiza los datos de contacto de una ficha existente.
        public bool Actualizar(Cliente cliente)
        {
            const string sql = @"
                UPDATE dbo.Clientes
                SET Nombre = @Nombre,
                    Apellido = @Apellido,
                    Telefono = @Telefono,
                    Email = @Email
                WHERE Id = @Id
                  AND BarberiaId = @BarberiaId;";

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = cliente.Nombre;
                comando.Parameters.Add("@Apellido", SqlDbType.NVarChar, 100).Value = cliente.Apellido;
                comando.Parameters.Add("@Telefono", SqlDbType.NVarChar, 30).Value = cliente.Telefono;
                comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = cliente.Email;
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = cliente.Id;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int)
                    .Value = cliente.BarberiaId;
                conexion.Open();

                // Si se modificó una fila, se guardaron los cambios de esa ficha.
                return comando.ExecuteNonQuery() == 1;
            }
        }

        // Cambia el estado de la ficha sin borrarla ni modificar la cuenta.
        public bool CambiarEstado(int id, bool activo, int barberiaId)
        {
            if (barberiaId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(barberiaId));

            const string sql = @"
                UPDATE dbo.Clientes
                SET Activo = @Activo
                WHERE Id = @Id
                  AND BarberiaId = @BarberiaId
                  AND Activo <> @Activo;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                comando.Parameters.Add("@Activo", SqlDbType.Bit).Value = activo;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                conexion.Open();
                return comando.ExecuteNonQuery() == 1;
            }
        }

        // Lee los datos de la fila actual y los guarda en un objeto Cliente.
        private Cliente LeerCliente(SqlDataReader lector)
        {
            return new Cliente
            {
                Id = (int)lector["Id"],
                BarberiaId = (int)lector["BarberiaId"],
                Nombre = (string)lector["Nombre"],
                Apellido = (string)lector["Apellido"],
                Telefono = (string)lector["Telefono"],
                Email = (string)lector["Email"],
                Activo = (bool)lector["Activo"]
            };
        }
    }
}
