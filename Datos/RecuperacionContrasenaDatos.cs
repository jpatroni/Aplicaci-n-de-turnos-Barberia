using System;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public sealed class RecuperacionContrasenaDatos
    {
        private const string CoincideCuenta = @" r.EmailRegistrado=u.EmailAcceso
            AND (r.BarberiaId=u.BarberiaId OR (r.BarberiaId IS NULL AND u.BarberiaId IS NULL))
            AND EXISTS(" + UsuarioDatos.SqlCuentaHabilitada + " AND u.Id=r.UsuarioId) ";

        public bool Solicitar(string email, int? localDelEnlace, byte[] origenHash, byte[] nonce, byte[] tokenHash, DateTime ahoraUtc)
        {
            return CrearSolicitud(email, localDelEnlace, null, null, origenHash, nonce, tokenHash, ahoraUtc);
        }

        public bool SolicitarDesdeTotalManager(int actorId, int localId, int usuarioId, byte[] origenHash, byte[] nonce, byte[] tokenHash, DateTime ahoraUtc)
        {
            if (actorId <= 0 || localId <= 0 || usuarioId <= 0) throw new UnauthorizedAccessException();
            return CrearSolicitud(null, localId, usuarioId, actorId, origenHash, nonce, tokenHash, ahoraUtc);
        }

        private bool CrearSolicitud(string email, int? local, int? usuarioId, int? actor, byte[] origenHash, byte[] nonce, byte[] tokenHash, DateTime ahora)
        {
            ValidarBytes(origenHash); ValidarBytes(nonce); ValidarBytes(tokenHash); ValidarUtc(ahora);
            if (!usuarioId.HasValue && !ReglasRegistro.EsEmailValido(email ?? "")) return false;
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    if (actor.HasValue) AutorizarManager(conexion, tx, actor.Value);
                    if (!AdmitirOrigen(conexion, tx, origenHash, ahora)) { tx.Commit(); return false; }
                    string filtro = usuarioId.HasValue
                        ? " AND u.Id=@Usuario AND u.BarberiaId=@Local AND u.Perfil IN(2,3);"
                        : " AND u.EmailAcceso=@Email AND (@Local IS NULL OR u.BarberiaId=@Local);";
                    int id, version; int? barberia; string correo;
                    using (var comando = new SqlCommand(UsuarioDatos.SqlCuentaHabilitada + filtro, conexion, tx))
                    {
                        comando.Parameters.Add("@Local", SqlDbType.Int).Value = (object)local ?? DBNull.Value;
                        comando.Parameters.Add("@Usuario", SqlDbType.Int).Value = (object)usuarioId ?? DBNull.Value;
                        comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email ?? "";
                        using (var lector = comando.ExecuteReader())
                        {
                            if (!lector.Read()) { lector.Close(); tx.Commit(); return false; }
                            id = (int)lector["Id"]; version = (int)lector["VersionCredenciales"];
                            barberia = lector["BarberiaId"] == DBNull.Value ? (int?)null : (int)lector["BarberiaId"];
                            correo = (string)lector["EmailAcceso"];
                        }
                    }
                    BloquearCuenta(conexion, tx, id);
                    // El bloqueo se toma antes de volver a leer: un cambio de contraseña
                    // concurrente no deja una solicitud con una versión anterior.
                    using (var revisar = new SqlCommand(UsuarioDatos.SqlCuentaHabilitada + filtro, conexion, tx))
                    {
                        revisar.Parameters.Add("@Local", SqlDbType.Int).Value = (object)local ?? DBNull.Value;
                        revisar.Parameters.Add("@Usuario", SqlDbType.Int).Value = (object)usuarioId ?? DBNull.Value;
                        revisar.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email ?? "";
                        using (var lector = revisar.ExecuteReader())
                        {
                            if (!lector.Read() || (int)lector["Id"] != id) { lector.Close(); tx.Commit(); return false; }
                            version = (int)lector["VersionCredenciales"];
                            barberia = lector["BarberiaId"] == DBNull.Value ? (int?)null : (int)lector["BarberiaId"];
                            correo = (string)lector["EmailAcceso"];
                        }
                    }
                    using (var enfriar = new SqlCommand(@"SELECT COUNT(*) FROM dbo.RecuperacionesContrasena
                        WHERE UsuarioId=@Usuario AND CreadaUtc>@Desde;", conexion, tx))
                    {
                        enfriar.Parameters.Add("@Usuario", SqlDbType.Int).Value = id;
                        enfriar.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = ahora.AddMinutes(-2);
                        if ((int)enfriar.ExecuteScalar() > 0) { tx.Commit(); return false; }
                    }
                    Guid referencia = Guid.NewGuid();
                    using (var comando = new SqlCommand(@"INSERT dbo.RecuperacionesContrasena
                        (Id,UsuarioId,BarberiaId,EmailRegistrado,VersionCredenciales,Nonce,TokenHash,CreadaUtc,VenceUtc,SolicitadaPor)
                        VALUES(@Id,@Usuario,@Local,@Email,@Version,@Nonce,@Hash,@Ahora,@Vence,@Actor);
                        INSERT dbo.CorreosRecuperacion(RecuperacionId,Tipo,ProximoIntentoUtc) VALUES(@Id,1,@Ahora);", conexion, tx))
                    {
                        comando.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = referencia;
                        comando.Parameters.Add("@Usuario", SqlDbType.Int).Value = id;
                        comando.Parameters.Add("@Local", SqlDbType.Int).Value = (object)barberia ?? DBNull.Value;
                        comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = correo;
                        comando.Parameters.Add("@Version", SqlDbType.Int).Value = version;
                        comando.Parameters.Add("@Nonce", SqlDbType.Binary, 32).Value = nonce;
                        comando.Parameters.Add("@Hash", SqlDbType.Binary, 32).Value = tokenHash;
                        comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = ahora;
                        comando.Parameters.Add("@Vence", SqlDbType.DateTime2).Value = ahora.AddMinutes(30);
                        comando.Parameters.Add("@Actor", SqlDbType.Int).Value = (object)actor ?? DBNull.Value;
                        comando.ExecuteNonQuery();
                    }
                    tx.Commit(); return true;
                }
            }
        }

        public bool EsValida(Guid referencia, byte[] tokenHash, DateTime ahoraUtc)
        {
            ValidarBytes(tokenHash); ValidarUtc(ahoraUtc);
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(SqlValida, conexion))
            {
                ParametrosToken(comando, referencia, tokenHash, ahoraUtc);
                conexion.Open(); return comando.ExecuteScalar() != null;
            }
        }

        private const string SqlValida = @"SELECT r.UsuarioId FROM dbo.RecuperacionesContrasena r
            INNER JOIN dbo.Usuarios u ON u.Id=r.UsuarioId
            WHERE r.Id=@Id AND r.TokenHash=@Hash AND r.UsadaUtc IS NULL AND r.VenceUtc>@Ahora
            AND r.VersionCredenciales=u.VersionCredenciales AND " + CoincideCuenta;

        public bool Restablecer(Guid referencia, byte[] tokenHash, string nuevoHash, DateTime ahoraUtc)
        {
            ValidarBytes(tokenHash); ValidarUtc(ahoraUtc);
            if (!ReglasAltaBarberia.EsHashValido(nuevoHash)) throw new ArgumentException("La contraseña no se pudo preparar.");
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                int usuarioId;
                using (var buscar = new SqlCommand(SqlValida, conexion))
                {
                    ParametrosToken(buscar, referencia, tokenHash, ahoraUtc);
                    object id = buscar.ExecuteScalar(); if (id == null) return false; usuarioId = (int)id;
                }
                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    BloquearCuenta(conexion, tx, usuarioId);
                    using (var validar = new SqlCommand(SqlValida, conexion, tx))
                    {
                        ParametrosToken(validar, referencia, tokenHash, ahoraUtc);
                        if (validar.ExecuteScalar() == null) { tx.Commit(); return false; }
                    }
                    using (var cambiar = new SqlCommand(@"UPDATE dbo.Usuarios SET PasswordHash=@Nueva,
                        VersionCredenciales=VersionCredenciales+1 WHERE Id=@Usuario;
                        UPDATE dbo.RecuperacionesContrasena SET UsadaUtc=@Ahora
                            WHERE UsuarioId=@Usuario AND UsadaUtc IS NULL;
                        UPDATE c SET Estado=2,LeaseId=NULL,LeaseHastaUtc=NULL FROM dbo.CorreosRecuperacion c
                            INNER JOIN dbo.RecuperacionesContrasena r ON r.Id=c.RecuperacionId
                            WHERE r.UsuarioId=@Usuario AND c.Tipo=1 AND c.Estado=0;
                        INSERT dbo.CorreosRecuperacion(RecuperacionId,Tipo,ProximoIntentoUtc) VALUES(@Id,2,@Ahora);", conexion, tx))
                    {
                        cambiar.Parameters.Add("@Usuario", SqlDbType.Int).Value = usuarioId;
                        cambiar.Parameters.Add("@Nueva", SqlDbType.NVarChar, 255).Value = nuevoHash;
                        cambiar.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = ahoraUtc;
                        cambiar.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = referencia;
                        cambiar.ExecuteNonQuery();
                    }
                    tx.Commit(); return true;
                }
            }
        }

        public CorreoRecuperacionPendiente TomarCorreo(DateTime ahoraUtc)
        {
            ValidarUtc(ahoraUtc);
            Guid lease = Guid.NewGuid(); long id;
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.ReadCommitted))
                using (var comando = new SqlCommand(@"UPDATE dbo.CorreosRecuperacion SET Estado=3,LeaseId=NULL,LeaseHastaUtc=NULL,
                    UltimoError='IntentosAgotados' WHERE Estado=0 AND Intentos>=5
                    AND (LeaseHastaUtc IS NULL OR LeaseHastaUtc<@Ahora);
                    ;WITH siguiente AS (
                    SELECT TOP(1) * FROM dbo.CorreosRecuperacion WITH(UPDLOCK,READPAST,READCOMMITTEDLOCK)
                    WHERE Estado=0 AND Intentos<5 AND ProximoIntentoUtc<=@Ahora
                      AND (LeaseHastaUtc IS NULL OR LeaseHastaUtc<@Ahora)
                    ORDER BY ProximoIntentoUtc,Id)
                    UPDATE siguiente SET LeaseId=@Lease,LeaseHastaUtc=DATEADD(MINUTE,5,@Ahora),Intentos=Intentos+1
                    OUTPUT INSERTED.Id;", conexion, tx))
                {
                    comando.Parameters.Add("@Lease", SqlDbType.UniqueIdentifier).Value = lease;
                    comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = ahoraUtc;
                    object valor = comando.ExecuteScalar(); tx.Commit(); if (valor == null) return null; id = (long)valor;
                }
            }
            return new CorreoRecuperacionPendiente { Id=id, LeaseId=lease };
        }

        // Se vuelve a comprobar la cuenta inmediatamente antes de preparar el envío.
        public CorreoRecuperacionPendiente LeerCorreoVigente(CorreoRecuperacionPendiente tomado, DateTime ahoraUtc)
        {
            ValidarUtc(ahoraUtc);
            const string sql = @"SELECT c.Tipo,c.Intentos,r.Id,r.Nonce,r.TokenHash,r.EmailRegistrado,r.VenceUtc,
                COALESCE(b.Nombre,N'BarberUP') AS NombreLocal
                FROM dbo.CorreosRecuperacion c INNER JOIN dbo.RecuperacionesContrasena r ON r.Id=c.RecuperacionId
                INNER JOIN dbo.Usuarios u ON u.Id=r.UsuarioId LEFT JOIN dbo.Barberias b ON b.Id=r.BarberiaId
                WHERE c.Id=@Correo AND c.LeaseId=@Lease AND c.Estado=0 AND c.LeaseHastaUtc>@Ahora
                AND ((c.Tipo=1 AND r.UsadaUtc IS NULL AND r.VenceUtc>@Ahora AND r.VersionCredenciales=u.VersionCredenciales)
                    OR (c.Tipo=2 AND r.UsadaUtc IS NOT NULL AND u.VersionCredenciales=r.VersionCredenciales+1))
                AND " + CoincideCuenta;
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Correo", SqlDbType.BigInt).Value = tomado.Id;
                comando.Parameters.Add("@Lease", SqlDbType.UniqueIdentifier).Value = tomado.LeaseId;
                comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = ahoraUtc;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                {
                    if (!lector.Read()) return null;
                    return new CorreoRecuperacionPendiente
                    {
                        Id=tomado.Id, LeaseId=tomado.LeaseId, Tipo=(byte)lector["Tipo"], Intentos=(int)lector["Intentos"],
                        RecuperacionId=(Guid)lector["Id"], Nonce=(byte[])lector["Nonce"], TokenHash=(byte[])lector["TokenHash"],
                        Email=(string)lector["EmailRegistrado"], NombreLocal=(string)lector["NombreLocal"], VenceUtc=(DateTime)lector["VenceUtc"]
                    };
                }
            }
        }

        public void CompletarCorreo(CorreoRecuperacionPendiente correo, int estado, DateTime ahoraUtc, string error = null)
        {
            if (estado < 0 || estado > 3) throw new ArgumentOutOfRangeException(nameof(estado));
            ValidarUtc(ahoraUtc);
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(@"UPDATE dbo.CorreosRecuperacion SET Estado=@Estado,
                EnviadoUtc=CASE WHEN @Estado=1 THEN @Ahora ELSE EnviadoUtc END,
                ProximoIntentoUtc=DATEADD(MINUTE,CASE WHEN Intentos<5 THEN Intentos*2 ELSE 10 END,@Ahora),
                LeaseId=NULL,LeaseHastaUtc=NULL,UltimoError=@Error
                WHERE Id=@Id AND LeaseId=@Lease AND Estado=0;", conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.BigInt).Value = correo.Id;
                comando.Parameters.Add("@Lease", SqlDbType.UniqueIdentifier).Value = correo.LeaseId;
                comando.Parameters.Add("@Estado", SqlDbType.TinyInt).Value = estado;
                comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = ahoraUtc;
                comando.Parameters.Add("@Error", SqlDbType.VarChar, 80).Value = (object)error ?? DBNull.Value;
                conexion.Open(); comando.ExecuteNonQuery();
            }
        }

        public void LimpiarIntentos(DateTime ahoraUtc)
        {
            ValidarUtc(ahoraUtc);
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand("DELETE TOP(1000) FROM dbo.IntentosRecuperacion WHERE CreadaUtc<@Desde;", conexion))
            {
                comando.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = ahoraUtc.AddDays(-1);
                conexion.Open(); comando.ExecuteNonQuery();
            }
        }

        private static bool AdmitirOrigen(SqlConnection conexion, SqlTransaction tx, byte[] origen, DateTime ahora)
        {
            using (var comando = new SqlCommand(@"IF (SELECT COUNT(*) FROM dbo.IntentosRecuperacion WITH(UPDLOCK,HOLDLOCK)
                WHERE OrigenHash=@Origen AND CreadaUtc>@Desde)>=8 SELECT 0;
                ELSE BEGIN INSERT dbo.IntentosRecuperacion(OrigenHash,CreadaUtc) VALUES(@Origen,@Ahora); SELECT 1; END;", conexion, tx))
            {
                comando.Parameters.Add("@Origen", SqlDbType.Binary, 32).Value = origen;
                comando.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = ahora.AddMinutes(-15);
                comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = ahora;
                return (int)comando.ExecuteScalar() == 1;
            }
        }

        private static void AutorizarManager(SqlConnection conexion, SqlTransaction tx, int actor)
        {
            using (var comando = new SqlCommand("SELECT COUNT(*) FROM dbo.Usuarios WITH(HOLDLOCK) WHERE Id=@Id AND Perfil=4 AND BarberiaId IS NULL AND ClienteId IS NULL;", conexion, tx))
            { comando.Parameters.Add("@Id", SqlDbType.Int).Value=actor; if ((int)comando.ExecuteScalar()!=1) throw new UnauthorizedAccessException(); }
        }
        private static void BloquearCuenta(SqlConnection conexion, SqlTransaction tx, int id)
        {
            using (var comando = new SqlCommand(@"DECLARE @r INT; EXEC @r=sys.sp_getapplock @Resource=@Recurso,
                @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=5000;
                IF @r<0 THROW 51010,'No se pudo completar la recuperación.',1;", conexion, tx))
            { comando.Parameters.Add("@Recurso",SqlDbType.NVarChar,100).Value="BarberUP_Recuperacion_"+id; comando.ExecuteNonQuery(); }
        }
        private static void ParametrosToken(SqlCommand c, Guid id, byte[] hash, DateTime ahora)
        { c.Parameters.Add("@Id",SqlDbType.UniqueIdentifier).Value=id; c.Parameters.Add("@Hash",SqlDbType.Binary,32).Value=hash; c.Parameters.Add("@Ahora",SqlDbType.DateTime2).Value=ahora; }
        private static void ValidarBytes(byte[] valor) { if (valor==null || valor.Length!=32) throw new ArgumentException("Identificador de recuperación no válido."); }
        private static void ValidarUtc(DateTime ahora) { if(ahora.Kind!=DateTimeKind.Utc) throw new ArgumentException("La fecha debe estar expresada en UTC."); }
    }
}
