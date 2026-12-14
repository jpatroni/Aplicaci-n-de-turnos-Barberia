using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public class BarberoDatos
    {
        private const string SqlInsertarBarbero = @"
            INSERT INTO dbo.Barberos
                (BarberiaId, Nombre, Apellido, Especialidad,
                 Descripcion, FotoUrl, Activo)
            VALUES
                (@BarberiaId, @Nombre, @Apellido, @Especialidad,
                 @Descripcion, @FotoUrl, 1);";

        private const string SqlModificarBarbero = @"
            UPDATE dbo.Barberos
            SET Nombre = @Nombre,
                Apellido = @Apellido,
                Especialidad = @Especialidad,
                Descripcion = @Descripcion,
                FotoUrl = @FotoUrl
            WHERE Id = @Id
              AND BarberiaId = @BarberiaId;";

        private const string SqlCambiarEstadoBarbero = @"
            UPDATE dbo.Barberos
            SET Activo = @Activo
            WHERE Id = @Id
              AND BarberiaId = @BarberiaId
              AND Activo <> @Activo;";

        // Obtiene todos los barberos de SQL Server.
        public List<Barbero> Listar()
        {
            List<Barbero> barberos = new List<Barbero>();

            const string sql = @"
                SELECT Id, BarberiaId, Nombre, Apellido, Especialidad,
                       Descripcion, FotoUrl, Activo
                FROM dbo.Barberos
                ORDER BY Apellido, Nombre, Id;";

            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();

                using (var comando = new SqlCommand(sql, conexion))
                using (var lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        Barbero barbero = LeerBarbero(lector);
                        barberos.Add(barbero);
                    }
                }
            }

            return barberos;
        }

        // Administración consulta únicamente los barberos de su local.
        public List<Barbero> ListarPorBarberia(int barberiaId)
        {
            if (barberiaId <= 0)
                throw new ArgumentOutOfRangeException(nameof(barberiaId));

            const string sql = @"
                SELECT Id, BarberiaId, Nombre, Apellido, Especialidad,
                       Descripcion, FotoUrl, Activo
                FROM dbo.Barberos
                WHERE BarberiaId = @BarberiaId
                ORDER BY Apellido, Nombre, Id;";

            var barberos = new List<Barbero>();

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                conexion.Open();

                using (var lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        barberos.Add(LeerBarbero(lector));
                    }
                }
            }

            return barberos;
        }

        // Busca un barbero por su Id.
        public Barbero BuscarPorId(int id)
        {
            const string sql = @"
                SELECT Id, BarberiaId, Nombre, Apellido, Especialidad,
                       Descripcion, FotoUrl, Activo
                FROM dbo.Barberos
                WHERE Id = @Id;";

            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();

                using (var comando = new SqlCommand(sql, conexion))
                {
                    comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    using (var lector = comando.ExecuteReader())
                    {
                        if (lector.Read())
                        {
                            return LeerBarbero(lector);
                        }

                        return null;
                    }
                }
            }
        }

        // Administración exige que la ficha pertenezca a su barbería.
        public Barbero BuscarPorId(int id, int barberiaId)
        {
            if (barberiaId <= 0)
                throw new ArgumentOutOfRangeException(nameof(barberiaId));

            const string sql = @"
                SELECT Id, BarberiaId, Nombre, Apellido, Especialidad,
                       Descripcion, FotoUrl, Activo
                FROM dbo.Barberos
                WHERE Id = @Id
                  AND BarberiaId = @BarberiaId;";

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                conexion.Open();

                using (var lector = comando.ExecuteReader())
                {
                    return lector.Read() ? LeerBarbero(lector) : null;
                }
            }
        }

        // ALTA: registra un barbero.
        public bool Alta(Barbero barbero)
        {
            ValidarBarbero(barbero);

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(SqlInsertarBarbero, conexion))
            {
                AgregarParametrosBarbero(comando, barbero);
                conexion.Open();

                return comando.ExecuteNonQuery() == 1;
            }
        }

        // MODIFICACION: cambia los datos de un barbero.
        public bool Modificacion(Barbero barbero)
        {
            ValidarBarbero(barbero);

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(SqlModificarBarbero, conexion))
            {
                AgregarParametrosBarbero(comando, barbero);
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = barbero.Id;

                conexion.Open();

                return comando.ExecuteNonQuery() == 1;
            }
        }

        // BAJA: desactiva un barbero sin eliminarlo.
        public bool Baja(int id, int barberiaId)
        {
            return CambiarEstado(id, false, barberiaId);
        }

        // Comprueba si existe un barbero con el mismo nombre y apellido.
        public bool ExisteBarbero(string nombre, string apellido)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.Barberos
                WHERE Nombre = @Nombre
                  AND Apellido = @Apellido;";

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = nombre;
                comando.Parameters.Add("@Apellido", SqlDbType.NVarChar, 100).Value = apellido;

                conexion.Open();

                return (int)comando.ExecuteScalar() > 0;
            }
        }

        private static void ValidarBarbero(Barbero barbero)
        {
            if (barbero == null)
                throw new ArgumentNullException(nameof(barbero));

            if (barbero.BarberiaId <= 0)
                throw new ArgumentException("El barbero debe tener una barbería.", nameof(barbero));

            if (string.IsNullOrWhiteSpace(barbero.Nombre)
                || string.IsNullOrWhiteSpace(barbero.Apellido))
                throw new ArgumentException("El nombre y apellido son obligatorios.", nameof(barbero));
        }

        // Alta y modificación comparten los mismos datos y la barbería de origen.
        private static void AgregarParametrosBarbero(SqlCommand comando, Barbero barbero)
        {
            comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barbero.BarberiaId;
            comando.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = barbero.Nombre;
            comando.Parameters.Add("@Apellido", SqlDbType.NVarChar, 100).Value = barbero.Apellido;
            comando.Parameters.Add("@Especialidad", SqlDbType.NVarChar, 100).Value = barbero.Especialidad ?? "";
            comando.Parameters.Add("@Descripcion", SqlDbType.NVarChar, -1).Value = barbero.Descripcion ?? "";
            comando.Parameters.Add("@FotoUrl", SqlDbType.NVarChar, 500).Value = barbero.FotoUrl ?? "";
        }

        // Convierte una fila de SQL Server en un objeto Barbero.
        private Barbero LeerBarbero(SqlDataReader lector)
        {
            return new Barbero
            {
                Id = (int)lector["Id"],
                BarberiaId = (int)lector["BarberiaId"],
                Nombre = (string)lector["Nombre"],
                Apellido = (string)lector["Apellido"],
                Especialidad = lector["Especialidad"] == DBNull.Value
                    ? "" : (string)lector["Especialidad"],
                Descripcion = lector["Descripcion"] == DBNull.Value
                    ? "" : (string)lector["Descripcion"],
                FotoUrl = lector["FotoUrl"] == DBNull.Value
                    ? "" : (string)lector["FotoUrl"],
                Activo = (bool)lector["Activo"]
            };
        }

        public bool Reactivar(int id, int barberiaId)
        {
            return CambiarEstado(id, true, barberiaId);
        }

        // Baja y reactivación conservan la ficha y sus turnos históricos.
        private bool CambiarEstado(int id, bool activo, int barberiaId)
        {
            if (barberiaId <= 0)
                throw new ArgumentOutOfRangeException(nameof(barberiaId));

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(SqlCambiarEstadoBarbero, conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@Activo", SqlDbType.Bit).Value = activo;
                conexion.Open();

                return comando.ExecuteNonQuery() == 1;
            }
        }
    }
}
