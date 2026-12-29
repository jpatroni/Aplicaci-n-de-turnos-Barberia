using System;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public sealed class ConfiguracionBarberiaDatos
    {
        public Barberia Leer(int usuarioId, int version, int barberiaId)
        {
            using (var conexion=ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx=conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    Autorizar(conexion,tx,usuarioId,version,barberiaId);
                    Barberia datos;
                    using (var q=new SqlCommand(BarberiaDatos.ConsultaPublica+" WHERE b.Id=@Local;",conexion,tx))
                    {
                        q.Parameters.Add("@Local",SqlDbType.Int).Value=barberiaId;
                        using (var lector=q.ExecuteReader()) { lector.Read(); datos=BarberiaDatos.LeerBarberia(lector); }
                    }
                    tx.Commit(); return datos;
                }
            }
        }

        public void Guardar(int usuarioId, int version, int barberiaId, Barberia solicitud)
        {
            var datos=ReglasConfiguracionBarberia.Normalizar(solicitud);
            using (var conexion=ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx=conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    Autorizar(conexion,tx,usuarioId,version,barberiaId);
                    const string sql=@"UPDATE dbo.Barberias SET Nombre=@Nombre WHERE Id=@Local;
                        UPDATE dbo.ConfiguracionBarberias SET Telefono=@Telefono,WhatsApp=@WhatsApp,Instagram=@Instagram,
                            Dias=@Dias,AperturaMinutos=@Apertura,CierreMinutos=@Cierre,ActualizadaUtc=SYSUTCDATETIME() WHERE BarberiaId=@Local;
                        IF @@ROWCOUNT=0 INSERT dbo.ConfiguracionBarberias(BarberiaId,Telefono,WhatsApp,Instagram,Dias,AperturaMinutos,CierreMinutos)
                            VALUES(@Local,@Telefono,@WhatsApp,@Instagram,@Dias,@Apertura,@Cierre);";
                    using (var q=new SqlCommand(sql,conexion,tx))
                    {
                        q.Parameters.Add("@Local",SqlDbType.Int).Value=barberiaId;
                        q.Parameters.Add("@Nombre",SqlDbType.NVarChar,100).Value=datos.Nombre;
                        q.Parameters.Add("@Telefono",SqlDbType.VarChar,15).Value=datos.Telefono;
                        q.Parameters.Add("@WhatsApp",SqlDbType.VarChar,15).Value=datos.WhatsApp;
                        q.Parameters.Add("@Instagram",SqlDbType.NVarChar,30).Value=datos.Instagram;
                        q.Parameters.Add("@Dias",SqlDbType.Int).Value=datos.Horario.Dias;
                        q.Parameters.Add("@Apertura",SqlDbType.Int).Value=datos.Horario.AperturaMinutos;
                        q.Parameters.Add("@Cierre",SqlDbType.Int).Value=datos.Horario.CierreMinutos;
                        q.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
        }

        private static void Autorizar(SqlConnection conexion, SqlTransaction tx, int usuario, int version, int local)
        {
            const string sql=@"SELECT COUNT(*) FROM dbo.Usuarios u WITH(UPDLOCK,HOLDLOCK)
                INNER JOIN dbo.Barberias b WITH(UPDLOCK,HOLDLOCK) ON b.Id=@Local
                WHERE u.Id=@Usuario AND u.VersionCredenciales=@Version AND u.ClienteId IS NULL
                    AND ((u.Perfil=2 AND u.BarberiaId=@Local AND b.Activo=1)
                        OR (u.Perfil=4 AND u.BarberiaId IS NULL));";
            using (var q=new SqlCommand(sql,conexion,tx))
            {
                q.Parameters.Add("@Usuario",SqlDbType.Int).Value=usuario;
                q.Parameters.Add("@Version",SqlDbType.Int).Value=version;
                q.Parameters.Add("@Local",SqlDbType.Int).Value=local;
                if (usuario<=0 || version<0 || local<=0 || (int)q.ExecuteScalar()!=1)
                    throw new UnauthorizedAccessException("Tu cuenta no puede configurar esta barbería.");
            }
        }
    }
}
