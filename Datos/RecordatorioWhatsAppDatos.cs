using System;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    // Solo para el procesador confiable: no es un endpoint ni recibe contexto de un formulario.
    public sealed class RecordatorioWhatsAppDatos
    {
        private const string Relaciones = @"
            INNER JOIN dbo.Clientes c ON c.Id=t.ClienteId AND c.BarberiaId=t.BarberiaId AND c.Activo=1
            INNER JOIN dbo.Barberias l ON l.Id=t.BarberiaId AND l.Activo=1
            INNER JOIN dbo.Barberos b ON b.Id=t.BarberoId AND b.BarberiaId=t.BarberiaId AND b.Activo=1
            INNER JOIN dbo.Servicios s ON s.Id=t.ServicioId AND s.BarberiaId=t.BarberiaId AND s.Activo=1
            INNER JOIN dbo.PreferenciasWhatsAppClientes p ON p.ClienteId=c.Id AND p.BarberiaId=c.BarberiaId
                AND p.PermiteRecordatorios=1 AND p.ConsentimientoUtc IS NOT NULL AND p.RetiradoUtc IS NULL
                AND p.VersionConsentimiento=@Texto
            INNER JOIN dbo.Usuarios u ON u.Id=p.UsuarioId AND u.BarberiaId=c.BarberiaId AND u.ClienteId=c.Id AND u.Perfil=1 ";
        private const string Coincide = @"t.Id=r.TurnoId AND t.BarberiaId=r.BarberiaId
            AND t.ClienteId=r.ClienteId AND t.BarberoId=r.BarberoId AND t.ServicioId=r.ServicioId
            AND t.FechaHora=r.FechaHoraLocal AND t.Estado=N'Confirmado'
            AND (t.AgendaActualizadaUtc IS NULL OR t.AgendaActualizadaUtc<=r.ProgramadoUtc)";

        public int Preparar(int barberiaId, DateTime ahoraUtc, int limite = 100)
        {
            ValidarContexto(barberiaId, ahoraUtc);
            if (limite < 1 || limite > 1000) throw new ArgumentOutOfRangeException(nameof(limite));
            string sql = @"
                DECLARE @Bloqueo INT,@Nuevos INT=0;
                EXEC @Bloqueo=sys.sp_getapplock @Resource=@Recurso,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=5000;
                IF @Bloqueo<0 THROW 51010,'No se pudo preparar la cola de WhatsApp.',1;
                UPDATE dbo.RecordatoriosWhatsApp SET Estado=4,UltimoError='ResultadoNoConfirmado'
                WHERE BarberiaId=@Local AND Estado=5 AND LeaseHastaUtc<=@Ahora;
                UPDATE r SET Estado=2,LeaseId=NULL,LeaseHastaUtc=NULL,UltimoError='TurnoOPermisoNoVigente'
                FROM dbo.RecordatoriosWhatsApp r WHERE r.BarberiaId=@Local AND r.Estado=0
                    AND (r.VenceUtc<=@Ahora OR NOT EXISTS(SELECT 1 FROM dbo.Turnos t " + Relaciones + " WHERE " + Coincide + @"));

                DECLARE @Candidatos TABLE(Turno INT,Cliente INT,Barbero INT,Servicio INT,Fecha DATETIME2,FechaUtc DATETIME2);
                INSERT @Candidatos
                SELECT TOP(@Limite) t.Id,t.ClienteId,t.BarberoId,t.ServicioId,t.FechaHora,h.FechaUtc
                FROM dbo.Turnos t " + Relaciones + @"
                CROSS APPLY(SELECT CAST(t.FechaHora AT TIME ZONE @Zona AT TIME ZONE 'UTC' AS DATETIME2) FechaUtc) h
                LEFT JOIN dbo.RecordatoriosWhatsApp r ON r.BarberiaId=t.BarberiaId AND r.TurnoId=t.Id AND r.FechaHoraLocal=t.FechaHora
                WHERE t.BarberiaId=@Local AND t.Estado=N'Confirmado' AND h.FechaUtc>DATEADD(HOUR,23,@Ahora)
                    AND ((t.AgendaActualizadaUtc IS NULL AND h.FechaUtc>=DATEADD(HOUR,24,@Ahora))
                        OR t.AgendaActualizadaUtc<=DATEADD(HOUR,-24,h.FechaUtc))
                    AND (r.Id IS NULL OR (r.Estado=2 AND r.InicioEnvioUtc IS NULL))
                ORDER BY h.FechaUtc,t.Id;
                UPDATE r SET Estado=0,ClienteId=c.Cliente,BarberoId=c.Barbero,ServicioId=c.Servicio,
                    FechaTurnoUtc=c.FechaUtc,ProgramadoUtc=DATEADD(HOUR,-24,c.FechaUtc),VenceUtc=DATEADD(HOUR,-23,c.FechaUtc),
                    LeaseId=NULL,LeaseHastaUtc=NULL,UltimoError=NULL
                FROM dbo.RecordatoriosWhatsApp r INNER JOIN @Candidatos c ON c.Turno=r.TurnoId AND c.Fecha=r.FechaHoraLocal
                WHERE r.BarberiaId=@Local AND r.Estado=2 AND r.InicioEnvioUtc IS NULL;
                SET @Nuevos=@@ROWCOUNT;
                INSERT dbo.RecordatoriosWhatsApp(BarberiaId,TurnoId,ClienteId,BarberoId,ServicioId,FechaHoraLocal,FechaTurnoUtc,ProgramadoUtc,VenceUtc)
                SELECT @Local,c.Turno,c.Cliente,c.Barbero,c.Servicio,c.Fecha,c.FechaUtc,DATEADD(HOUR,-24,c.FechaUtc),DATEADD(HOUR,-23,c.FechaUtc)
                FROM @Candidatos c WHERE NOT EXISTS(SELECT 1 FROM dbo.RecordatoriosWhatsApp r
                    WHERE r.BarberiaId=@Local AND r.TurnoId=c.Turno AND r.FechaHoraLocal=c.Fecha);
                SELECT @Nuevos+@@ROWCOUNT;";
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var transaccion = conexion.BeginTransaction())
                using (var comando = new SqlCommand(sql, conexion, transaccion))
                {
                    AgregarContexto(comando, barberiaId, ahoraUtc);
                    comando.Parameters.Add("@Limite", SqlDbType.Int).Value = limite;
                    comando.Parameters.Add("@Zona", SqlDbType.NVarChar, 80).Value = HorarioTurnos.IdZona;
                    comando.Parameters.Add("@Recurso", SqlDbType.NVarChar, 100).Value = "BarberUP_PrepararWhatsApp_" + barberiaId;
                    int preparados = (int)comando.ExecuteScalar();
                    transaccion.Commit();
                    return preparados;
                }
            }
        }

        public RecordatorioWhatsAppPendiente Tomar(int barberiaId, DateTime ahoraUtc)
        {
            ValidarContexto(barberiaId, ahoraUtc);
            const string sql = @";WITH siguiente AS(
                SELECT TOP(1) * FROM dbo.RecordatoriosWhatsApp WITH(UPDLOCK,READPAST,READCOMMITTEDLOCK)
                WHERE BarberiaId=@Local AND Estado=0 AND ProgramadoUtc<=@Ahora AND VenceUtc>@Ahora
                    AND (LeaseHastaUtc IS NULL OR LeaseHastaUtc<=@Ahora) ORDER BY ProgramadoUtc,Id)
                UPDATE siguiente SET LeaseId=@Lease,LeaseHastaUtc=DATEADD(MINUTE,5,@Ahora)
                OUTPUT INSERTED.Id;";
            Guid lease = Guid.NewGuid();
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                AgregarContexto(comando, barberiaId, ahoraUtc);
                comando.Parameters.Add("@Lease", SqlDbType.UniqueIdentifier).Value = lease;
                conexion.Open();
                object id = comando.ExecuteScalar();
                return id == null ? null : new RecordatorioWhatsAppPendiente { Id = (long)id, LeaseId = lease, BarberiaId = barberiaId };
            }
        }

        public RecordatorioWhatsAppPendiente ComenzarEnvio(RecordatorioWhatsAppPendiente tomado, int barberiaId, DateTime ahoraUtc)
        {
            ValidarTomado(tomado, barberiaId, ahoraUtc);
            string sql = @"UPDATE r SET Estado=5,InicioEnvioUtc=@Ahora
                OUTPUT INSERTED.Id,INSERTED.FechaHoraLocal,p.Telefono,l.Nombre,c.Nombre,b.Nombre+' '+b.Apellido,s.Nombre
                FROM dbo.RecordatoriosWhatsApp r INNER JOIN dbo.Turnos t ON " + Coincide + Relaciones + @"
                WHERE r.Id=@Id AND r.BarberiaId=@Local AND r.Estado=0 AND r.LeaseId=@Lease
                    AND r.LeaseHastaUtc>@Ahora AND r.ProgramadoUtc<=@Ahora AND r.VenceUtc>@Ahora;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                AgregarTomado(comando, tomado, barberiaId, ahoraUtc);
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                {
                    if (!lector.Read()) return null;
                    return new RecordatorioWhatsAppPendiente
                    {
                        Id = tomado.Id, LeaseId = tomado.LeaseId, BarberiaId = barberiaId, Telefono = lector.GetString(2),
                        Turno = new RecordatorioTurnoPendiente { BarberiaId = barberiaId, FechaHoraLocal = lector.GetDateTime(1),
                            NombreLocal = lector.GetString(3), Cliente = lector.GetString(4), Barbero = lector.GetString(5), Servicio = lector.GetString(6) }
                    };
                }
            }
        }

        public void CancelarPendiente(RecordatorioWhatsAppPendiente tomado, int barberiaId, DateTime ahoraUtc)
        {
            ValidarTomado(tomado, barberiaId, ahoraUtc);
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(@"UPDATE dbo.RecordatoriosWhatsApp
                SET Estado=2,LeaseId=NULL,LeaseHastaUtc=NULL,UltimoError='TurnoOPermisoNoVigente'
                WHERE Id=@Id AND BarberiaId=@Local AND Estado=0 AND LeaseId=@Lease;", conexion))
            {
                AgregarTomado(comando, tomado, barberiaId, ahoraUtc);
                conexion.Open(); comando.ExecuteNonQuery();
            }
        }

        public void Completar(RecordatorioWhatsAppPendiente tomado, int barberiaId, DateTime ahoraUtc,
            EstadoRecordatorioWhatsApp estado, string idMensaje = null, string error = null)
        {
            ValidarTomado(tomado, barberiaId, ahoraUtc);
            if (estado != EstadoRecordatorioWhatsApp.Aceptado && estado != EstadoRecordatorioWhatsApp.DatosInvalidos && estado != EstadoRecordatorioWhatsApp.Incierto)
                throw new ArgumentOutOfRangeException(nameof(estado));
            if (estado == EstadoRecordatorioWhatsApp.Aceptado && (string.IsNullOrWhiteSpace(idMensaje) || idMensaje.Length > 512))
                throw new ArgumentException("Falta un identificador válido de aceptación.", nameof(idMensaje));
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(@"UPDATE dbo.RecordatoriosWhatsApp SET Estado=@Estado,
                AceptadoUtc=CASE WHEN @Estado=1 THEN @Ahora END,IdMensaje=@Mensaje,UltimoError=@Error,LeaseId=NULL,LeaseHastaUtc=NULL
                WHERE Id=@Id AND BarberiaId=@Local AND LeaseId=@Lease AND Estado IN(4,5) AND InicioEnvioUtc IS NOT NULL;", conexion))
            {
                AgregarTomado(comando, tomado, barberiaId, ahoraUtc);
                comando.Parameters.Add("@Estado", SqlDbType.TinyInt).Value = (byte)estado;
                comando.Parameters.Add("@Mensaje", SqlDbType.NVarChar, 512).Value = estado == EstadoRecordatorioWhatsApp.Aceptado ? (object)idMensaje : DBNull.Value;
                comando.Parameters.Add("@Error", SqlDbType.VarChar, 80).Value = error == null ? (object)DBNull.Value : error.Substring(0, Math.Min(error.Length,80));
                conexion.Open(); comando.ExecuteNonQuery();
            }
        }

        private static void ValidarContexto(int barberiaId, DateTime ahoraUtc)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe estar en UTC.", nameof(ahoraUtc));
        }

        private static void ValidarTomado(RecordatorioWhatsAppPendiente tomado, int barberiaId, DateTime ahoraUtc)
        {
            ValidarContexto(barberiaId, ahoraUtc);
            if (tomado == null || tomado.Id <= 0 || tomado.LeaseId == Guid.Empty || tomado.BarberiaId != barberiaId)
                throw new ArgumentException("El mensaje reservado no corresponde a esta barbería.");
        }

        private static void AgregarContexto(SqlCommand comando, int barberiaId, DateTime ahoraUtc)
        {
            comando.Parameters.Add("@Local", SqlDbType.Int).Value = barberiaId;
            comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = ahoraUtc;
            comando.Parameters.Add("@Texto", SqlDbType.VarChar, 40).Value = ReglasPreferenciaWhatsApp.VersionConsentimiento;
        }

        private static void AgregarTomado(SqlCommand comando, RecordatorioWhatsAppPendiente tomado, int barberiaId, DateTime ahoraUtc)
        {
            AgregarContexto(comando, barberiaId, ahoraUtc);
            comando.Parameters.Add("@Id", SqlDbType.BigInt).Value = tomado.Id;
            comando.Parameters.Add("@Lease", SqlDbType.UniqueIdentifier).Value = tomado.LeaseId;
        }
    }
}
