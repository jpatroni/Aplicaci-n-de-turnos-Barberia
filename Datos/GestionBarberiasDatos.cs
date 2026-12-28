using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public sealed class GestionBarberiasDatos
    {
        public List<ResumenBarberiaTotalManager> ListarDetalles(int totalManagerId)
        {
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    Autorizar(conexion, tx, totalManagerId);
                    var locales = new List<ResumenBarberiaTotalManager>();
                    var porId = new Dictionary<int, ResumenBarberiaTotalManager>();
                    const string sql = @"SELECT b.Id,b.Nombre,b.Slug,b.Activo,
                        (SELECT COUNT(*) FROM dbo.Clientes c WHERE c.BarberiaId=b.Id) AS Clientes,
                        (SELECT COUNT(*) FROM dbo.Barberos p WHERE p.BarberiaId=b.Id) AS Barberos,
                        (SELECT COUNT(*) FROM dbo.Servicios s WHERE s.BarberiaId=b.Id) AS Servicios,
                        (SELECT COUNT(*) FROM dbo.Turnos t WHERE t.BarberiaId=b.Id) AS Turnos
                        FROM dbo.Barberias b ORDER BY b.Nombre,b.Id;
                        SELECT u.Id,u.BarberiaId,u.EmailAcceso,u.Perfil FROM dbo.Usuarios u
                        INNER JOIN dbo.Barberias b ON b.Id=u.BarberiaId
                        WHERE u.Perfil IN(2,3) AND u.ClienteId IS NULL
                        ORDER BY u.BarberiaId,u.Perfil,u.EmailAcceso;";
                    using (var comando = new SqlCommand(sql, conexion, tx))
                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            var local = new ResumenBarberiaTotalManager
                            {
                                Id=(int)lector["Id"], Nombre=(string)lector["Nombre"],
                                Slug=lector["Slug"] as string ?? "", Activo=(bool)lector["Activo"],
                                Clientes=(int)lector["Clientes"], Barberos=(int)lector["Barberos"],
                                Servicios=(int)lector["Servicios"], Turnos=(int)lector["Turnos"]
                            };
                            locales.Add(local); porId.Add(local.Id, local);
                        }
                        lector.NextResult();
                        while (lector.Read())
                            if (porId.TryGetValue((int)lector["BarberiaId"], out var local))
                                local.Cuentas.Add(new CuentaEquipoTotalManager
                                {
                                    Id=(int)lector["Id"], BarberiaId=(int)lector["BarberiaId"],
                                    Email=(string)lector["EmailAcceso"],
                                    Perfil=(PerfilUsuario)(int)lector["Perfil"]
                                });
                    }
                    tx.Commit();
                    return locales;
                }
            }
        }

        public List<Barberia> Listar(int totalManagerId)
        {
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    Autorizar(conexion, tx, totalManagerId);
                    var locales = new List<Barberia>();
                    using (var comando = new SqlCommand("SELECT Id, Nombre, Slug, Activo FROM dbo.Barberias ORDER BY Nombre, Id;", conexion, tx))
                    using (var lector = comando.ExecuteReader())
                        while (lector.Read()) locales.Add(new Barberia
                        {
                            Id = (int)lector["Id"], Nombre = (string)lector["Nombre"],
                            Slug = lector["Slug"] as string ?? "", Activo = (bool)lector["Activo"]
                        });
                    tx.Commit();
                    return locales;
                }
            }
        }

        // Una transacción crea el local y sus cuentas; no permite altas parciales.
        public int Crear(int totalManagerId, AltaBarberia solicitud)
        {
            string error = ReglasAltaBarberia.Validar(solicitud);
            if (error.Length > 0) throw new ArgumentException(error);
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    Autorizar(conexion, tx, totalManagerId);
                    ComprobarDisponibilidad(conexion, tx, solicitud);
                    int id = InsertarLocal(conexion, tx, solicitud);
                    InsertarPersonal(conexion, tx, id, solicitud.EmailAdministracion, solicitud.HashAdministracion, PerfilUsuario.Administrador);
                    if (!string.IsNullOrEmpty(solicitud.EmailRecepcion))
                        InsertarPersonal(conexion, tx, id, solicitud.EmailRecepcion, solicitud.HashRecepcion, PerfilUsuario.Recepcionista);
                    tx.Commit();
                    return id;
                }
            }
        }

        public bool CambiarEstado(int totalManagerId, int barberiaId, bool activo)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    Autorizar(conexion, tx, totalManagerId);
                    using (var comando = new SqlCommand("UPDATE dbo.Barberias SET Activo=@Activo WHERE Id=@Id AND Activo<>@Activo;", conexion, tx))
                    {
                        comando.Parameters.Add("@Id", SqlDbType.Int).Value = barberiaId;
                        comando.Parameters.Add("@Activo", SqlDbType.Bit).Value = activo;
                        bool modificado = comando.ExecuteNonQuery() == 1;
                        tx.Commit();
                        return modificado;
                    }
                }
            }
        }

        private static void Autorizar(SqlConnection conexion, SqlTransaction tx, int id)
        {
            const string sql = @"SELECT COUNT(*) FROM dbo.Usuarios WITH (UPDLOCK,HOLDLOCK)
                WHERE Id=@Id AND Perfil=4 AND BarberiaId IS NULL AND ClienteId IS NULL;";
            using (var comando = new SqlCommand(sql, conexion, tx))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                if (id <= 0 || (int)comando.ExecuteScalar() != 1)
                    throw new UnauthorizedAccessException("Esta operación es exclusiva de TotalManager.");
            }
        }

        private static void ComprobarDisponibilidad(SqlConnection conexion, SqlTransaction tx, AltaBarberia alta)
        {
            const string sql = @"IF EXISTS(SELECT 1 FROM dbo.Barberias WITH(UPDLOCK,HOLDLOCK) WHERE Slug=@Slug)
                    SELECT 1;
                ELSE IF EXISTS(SELECT 1 FROM dbo.Usuarios WITH(UPDLOCK,HOLDLOCK) WHERE EmailAcceso=@Admin OR EmailAcceso=@Recepcion)
                    SELECT 2;
                ELSE SELECT 0;";
            using (var comando = new SqlCommand(sql, conexion, tx))
            {
                comando.Parameters.Add("@Slug", SqlDbType.NVarChar, 80).Value = alta.Slug;
                comando.Parameters.Add("@Admin", SqlDbType.NVarChar, 254).Value = alta.EmailAdministracion;
                comando.Parameters.Add("@Recepcion", SqlDbType.NVarChar, 254).Value = alta.EmailRecepcion ?? "";
                int conflicto = (int)comando.ExecuteScalar();
                if (conflicto == 1) throw new ArgumentException("Ese enlace ya está en uso. Elegí otro.");
                if (conflicto == 2) throw new ArgumentException("Uno de los correos ya tiene una cuenta. Usá otro correo.");
            }
        }

        private static int InsertarLocal(SqlConnection conexion, SqlTransaction tx, AltaBarberia alta)
        {
            const string sql = "INSERT dbo.Barberias(Nombre,Slug,Activo) OUTPUT INSERTED.Id VALUES(@Nombre,@Slug,1);";
            using (var comando = new SqlCommand(sql, conexion, tx))
            {
                comando.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = alta.Nombre.Trim();
                comando.Parameters.Add("@Slug", SqlDbType.NVarChar, 80).Value = alta.Slug;
                return (int)comando.ExecuteScalar();
            }
        }

        private static void InsertarPersonal(SqlConnection conexion, SqlTransaction tx, int local, string email, string hash, PerfilUsuario perfil)
        {
            const string sql = @"INSERT dbo.Usuarios(BarberiaId,EmailAcceso,Perfil,ClienteId,PasswordHash)
                VALUES(@Local,@Email,@Perfil,NULL,@Hash);";
            using (var comando = new SqlCommand(sql, conexion, tx))
            {
                comando.Parameters.Add("@Local", SqlDbType.Int).Value = local;
                comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email;
                comando.Parameters.Add("@Perfil", SqlDbType.Int).Value = (int)perfil;
                comando.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = hash;
                comando.ExecuteNonQuery();
            }
        }
    }
}
