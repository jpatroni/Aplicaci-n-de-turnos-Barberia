using System;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public sealed class PreferenciaWhatsAppDatos
    {
        private const string CuentaPropia = @"
            FROM dbo.Usuarios u
            INNER JOIN dbo.Clientes c ON c.Id=u.ClienteId AND c.BarberiaId=u.BarberiaId
            INNER JOIN dbo.Barberias b ON b.Id=u.BarberiaId
            WHERE u.Id=@Usuario AND u.BarberiaId=@Local AND u.Perfil=1
                AND u.VersionCredenciales=@Version AND c.Activo=1 AND b.Activo=1";

        public PreferenciaWhatsApp LeerPropia(int usuarioId, int versionCredenciales, int barberiaId)
        {
            ValidarContexto(usuarioId, versionCredenciales, barberiaId);
            string sql = @"SELECT p.Telefono,p.PermiteRecordatorios,p.ConsentimientoUtc,p.RetiradoUtc
                FROM (SELECT c.Id ClienteId,c.BarberiaId " + CuentaPropia + @") propia
                LEFT JOIN dbo.PreferenciasWhatsAppClientes p
                    ON p.ClienteId=propia.ClienteId AND p.BarberiaId=propia.BarberiaId;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                AgregarContexto(comando, usuarioId, versionCredenciales, barberiaId);
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                {
                    if (!lector.Read()) return null;
                    return new PreferenciaWhatsApp
                    {
                        Telefono = lector.IsDBNull(0) ? string.Empty : lector.GetString(0),
                        PermiteRecordatorios = !lector.IsDBNull(1) && lector.GetBoolean(1),
                        ConsentimientoUtc = lector.IsDBNull(2) ? (DateTime?)null : DateTime.SpecifyKind(lector.GetDateTime(2), DateTimeKind.Utc),
                        RetiradoUtc = lector.IsDBNull(3) ? (DateTime?)null : DateTime.SpecifyKind(lector.GetDateTime(3), DateTimeKind.Utc)
                    };
                }
            }
        }

        public void GuardarPropia(int usuarioId, int versionCredenciales, int barberiaId,
            string telefono, bool permiteRecordatorios)
        {
            ValidarContexto(usuarioId, versionCredenciales, barberiaId);
            // La baja siempre debe ser posible, aunque el teléfono ingresado sea inválido.
            string numero = permiteRecordatorios ? ReglasPreferenciaWhatsApp.NormalizarTelefono(telefono) : string.Empty;
            const string sql = @"
                DECLARE @Cliente INT, @Ahora DATETIME2=SYSUTCDATETIME();
                SELECT @Cliente=c.Id
                FROM dbo.Usuarios u WITH(UPDLOCK,HOLDLOCK)
                INNER JOIN dbo.Clientes c WITH(UPDLOCK,HOLDLOCK) ON c.Id=u.ClienteId AND c.BarberiaId=u.BarberiaId
                INNER JOIN dbo.Barberias b WITH(HOLDLOCK) ON b.Id=u.BarberiaId
                WHERE u.Id=@Usuario AND u.BarberiaId=@Local AND u.Perfil=1
                    AND u.VersionCredenciales=@Version AND c.Activo=1 AND b.Activo=1;
                IF @Cliente IS NULL THROW 51020,'La cuenta no puede modificar estas preferencias.',1;

                UPDATE dbo.PreferenciasWhatsAppClientes
                SET ConsentimientoUtc=CASE WHEN @Permite=1 THEN
                        CASE WHEN PermiteRecordatorios=1 AND Telefono=@Telefono AND VersionConsentimiento=@Texto
                            THEN ConsentimientoUtc ELSE @Ahora END ELSE ConsentimientoUtc END,
                    RetiradoUtc=CASE WHEN @Permite=1 THEN NULL
                        WHEN PermiteRecordatorios=0 THEN COALESCE(RetiradoUtc,@Ahora) ELSE @Ahora END,
                    Telefono=@Telefono,PermiteRecordatorios=@Permite,UsuarioId=@Usuario,
                    VersionConsentimiento=@Texto,ActualizadaUtc=@Ahora
                WHERE BarberiaId=@Local AND ClienteId=@Cliente;
                IF @@ROWCOUNT=0
                    INSERT dbo.PreferenciasWhatsAppClientes(BarberiaId,ClienteId,UsuarioId,Telefono,
                        PermiteRecordatorios,VersionConsentimiento,ConsentimientoUtc,RetiradoUtc,ActualizadaUtc)
                    VALUES(@Local,@Cliente,@Usuario,@Telefono,@Permite,@Texto,
                        CASE WHEN @Permite=1 THEN @Ahora END,CASE WHEN @Permite=0 THEN @Ahora END,@Ahora);";
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                using (var comando = new SqlCommand(sql, conexion, transaccion))
                {
                    AgregarContexto(comando, usuarioId, versionCredenciales, barberiaId);
                    comando.Parameters.Add("@Telefono", SqlDbType.VarChar, 15).Value = numero;
                    comando.Parameters.Add("@Permite", SqlDbType.Bit).Value = permiteRecordatorios;
                    comando.Parameters.Add("@Texto", SqlDbType.VarChar, 40).Value = ReglasPreferenciaWhatsApp.VersionConsentimiento;
                    try { comando.ExecuteNonQuery(); transaccion.Commit(); }
                    catch (SqlException ex) when (ex.Number == 51020)
                    { throw new UnauthorizedAccessException("La cuenta no puede modificar estas preferencias."); }
                }
            }
        }

        private static void ValidarContexto(int usuarioId, int versionCredenciales, int barberiaId)
        {
            if (usuarioId <= 0 || barberiaId <= 0 || versionCredenciales < 0)
                throw new ArgumentException("El contexto de la cuenta no es válido.");
        }

        private static void AgregarContexto(SqlCommand comando, int usuarioId, int version, int barberiaId)
        {
            comando.Parameters.Add("@Usuario", SqlDbType.Int).Value = usuarioId;
            comando.Parameters.Add("@Version", SqlDbType.Int).Value = version;
            comando.Parameters.Add("@Local", SqlDbType.Int).Value = barberiaId;
        }
    }
}
