using Dominio;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;

namespace Datos
{
    // La clase que va a guardar el registro en SQL Server.
    public class RegistroDatos
    {
        // Organiza el registro completo.
        public int RegistrarCliente(Cliente cliente, string passwordHash, int barberiaId)
        {
            ValidarRegistro(cliente, passwordHash, barberiaId);

            // Busca en Web.config dónde está la base de datos mediante Infraestructura.
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();

                // La ficha y la cuenta van a compartir esta transacción.
                using (var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    if (!BarberiaActiva(conexion, transaccion, barberiaId))
                        throw new ArgumentException("La barbería no está disponible.", nameof(barberiaId));

                    int clienteId = InsertarCliente(conexion, transaccion, cliente, barberiaId);
                    // aca guardo al cuenta y ademas la vinculo con al ficha recien creada
                    InsertarUsuarioCliente(conexion, transaccion,
                        clienteId, cliente.Email, passwordHash, barberiaId);


                    transaccion.Commit();
                    return clienteId;

                }
            }
        }

        // Protege también las llamadas que no vengan del formulario web.
        private void ValidarRegistro(Cliente cliente, string passwordHash, int barberiaId)
        {
            string error = ReglasRegistro.ValidarCliente(cliente);
            if (!string.IsNullOrEmpty(error))
                throw new ArgumentException(error, nameof(cliente));

            if (barberiaId <= 0)
                throw new ArgumentOutOfRangeException(nameof(barberiaId));

            if (cliente.Id != 0 || (cliente.BarberiaId != 0 && cliente.BarberiaId != barberiaId))
                throw new ArgumentException("La ficha nueva no corresponde a esta barbería.", nameof(cliente));

            if (string.IsNullOrWhiteSpace(passwordHash) || passwordHash.Length > 255)
                throw new ArgumentException("La contraseña no se pudo preparar.", nameof(passwordHash));
        }

        private bool BarberiaActiva(SqlConnection conexion, SqlTransaction transaccion, int barberiaId)
        {
            const string sql = @"
                SELECT COUNT(*) FROM dbo.Barberias WITH (HOLDLOCK)
                WHERE Id = @BarberiaId AND Activo = 1;";

            using (var comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                return (int)comando.ExecuteScalar() == 1;
            }
        }

        // Hace una tarea puntual: guardar la ficha.
        private int InsertarCliente(
            SqlConnection conexion,
            SqlTransaction transaccion,
            Cliente cliente, int barberiaId)
        {
            const string sqlCliente = @"
                INSERT INTO dbo.Clientes (BarberiaId, Nombre, Apellido, Telefono, Email, Activo)
                OUTPUT INSERTED.Id
                VALUES (@BarberiaId, @Nombre, @Apellido, @Telefono, @Email, 1);";

            using (var comando = new SqlCommand(sqlCliente, conexion, transaccion))
            {
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = cliente.Nombre;
                comando.Parameters.Add("@Apellido", SqlDbType.NVarChar, 100).Value = cliente.Apellido;
                comando.Parameters.Add("@Telefono", SqlDbType.NVarChar, 30).Value = cliente.Telefono;
                comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = cliente.Email;

                // Ejecuta el INSERT y devuelve el Id que generó SQL Server.
                return (int)comando.ExecuteScalar();
            }
        }

        // Guarda la cuenta y la vincula con la ficha mediante clienteId.
        private void InsertarUsuarioCliente(
            SqlConnection conexion,
            SqlTransaction transaccion,
            int clienteId,
            string emailAcceso,
            string passwordHash, int barberiaId)
        {
            const string sqlUsuario = @"
                INSERT INTO dbo.Usuarios (BarberiaId, EmailAcceso, Perfil, ClienteId, PasswordHash)
                VALUES (@BarberiaId, @EmailAcceso, @Perfil, @ClienteId, @PasswordHash);";

            using (var comando = new SqlCommand(sqlUsuario, conexion, transaccion))
            {
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@EmailAcceso", SqlDbType.NVarChar, 254).Value = emailAcceso;

                // Tanto el registro público como el alta desde Recepción crean cuentas de Cliente.
                comando.Parameters.Add("@Perfil", SqlDbType.Int).Value = (int)PerfilUsuario.Cliente;

                comando.Parameters.Add("@ClienteId", SqlDbType.Int).Value = clienteId;
                comando.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 255).Value = passwordHash;

                // Ejecuta el INSERT. Acá no necesitamos recuperar el Id de la cuenta.
                comando.ExecuteNonQuery();
            }
        }
    }
}
