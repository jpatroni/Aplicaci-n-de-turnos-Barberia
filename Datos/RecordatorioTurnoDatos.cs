using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public sealed class RecordatorioTurnoDatos
    {
        private const string Relaciones = @" FROM dbo.Turnos t
            INNER JOIN dbo.Barberias l ON l.Id=t.BarberiaId AND l.Activo=1
            INNER JOIN dbo.Clientes c ON c.Id=t.ClienteId AND c.BarberiaId=t.BarberiaId AND c.Activo=1
            INNER JOIN dbo.Barberos b ON b.Id=t.BarberoId AND b.BarberiaId=t.BarberiaId AND b.Activo=1
            INNER JOIN dbo.Servicios s ON s.Id=t.ServicioId AND s.BarberiaId=t.BarberiaId AND s.Activo=1 ";
        private const string Coincide = @"t.BarberiaId=r.BarberiaId AND t.Id=r.TurnoId
            AND t.ClienteId=r.ClienteId AND t.BarberoId=r.BarberoId AND t.ServicioId=r.ServicioId
            AND t.FechaHora=r.FechaHoraLocal AND t.Estado=N'Confirmado'
            AND (t.AgendaActualizadaUtc IS NULL OR t.AgendaActualizadaUtc<=r.ProgramadoUtc)";
        private sealed class Candidato
        {
            public int Turno, Local, Cliente, Barbero, Servicio;
            public DateTime FechaLocal, FechaUtc, Programado;
        }

        public int Preparar(DateTime ahoraUtc, int limite=100)
        {
            ValidarUtc(ahoraUtc);
            if(limite<1 || limite>1000) throw new ArgumentOutOfRangeException(nameof(limite));
            using(var conexion=ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using(var tx=conexion.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    BloquearPreparacion(conexion,tx);
                    CancelarNoVigentes(conexion,tx,ahoraUtc);
                    var candidatos=LeerCandidatos(conexion,tx,ahoraUtc,limite);
                    int preparados=0;
                    foreach(var candidato in candidatos) preparados+=Guardar(conexion,tx,candidato);
                    tx.Commit(); return preparados;
                }
            }
        }

        private static void BloquearPreparacion(SqlConnection conexion,SqlTransaction tx)
        {
            using(var q=new SqlCommand(@"DECLARE @r INT; EXEC @r=sys.sp_getapplock
                @Resource=N'BarberUP_PrepararRecordatorios',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=5000;
                IF @r<0 THROW 51010,'No se pudo preparar la cola de recordatorios.',1;",conexion,tx)) q.ExecuteNonQuery();
        }

        private static void CancelarNoVigentes(SqlConnection conexion,SqlTransaction tx,DateTime ahora)
        {
            using(var q=new SqlCommand(@"UPDATE r SET Estado=2,LeaseId=NULL,LeaseHastaUtc=NULL,
                UltimoError=CASE WHEN r.VenceUtc<=@Ahora THEN 'FueraDeVentana' ELSE 'TurnoNoVigente' END
                FROM dbo.RecordatoriosTurnos r WHERE r.Estado=0 AND (r.VenceUtc<=@Ahora
                OR NOT EXISTS(SELECT 1 "+Relaciones+" WHERE "+Coincide+"));",conexion,tx))
            {q.Parameters.Add("@Ahora",SqlDbType.DateTime2).Value=ahora;q.ExecuteNonQuery();}
        }

        private static List<Candidato> LeerCandidatos(SqlConnection conexion,SqlTransaction tx,DateTime ahora,int limite)
        {
            string sql=@"SELECT TOP(@Limite) t.Id,t.BarberiaId,t.ClienteId,t.BarberoId,t.ServicioId,t.FechaHora,h.FechaUtc,
                DATEADD(HOUR,-24,h.FechaUtc) Programado"+Relaciones+@"
                CROSS APPLY(SELECT CAST(t.FechaHora AT TIME ZONE @Zona AT TIME ZONE 'UTC' AS DATETIME2) FechaUtc) h
                LEFT JOIN dbo.RecordatoriosTurnos r ON r.BarberiaId=t.BarberiaId AND r.TurnoId=t.Id AND r.FechaHoraLocal=t.FechaHora
                WHERE t.Estado=N'Confirmado' AND h.FechaUtc>DATEADD(HOUR,23,@Ahora)
                AND ((t.AgendaActualizadaUtc IS NULL AND h.FechaUtc>=DATEADD(HOUR,24,@Ahora))
                    OR t.AgendaActualizadaUtc<=DATEADD(HOUR,-24,h.FechaUtc))
                AND (r.Id IS NULL OR (r.Estado=2 AND r.EnviadoUtc IS NULL))
                AND c.Email LIKE N'%_@_%._%' ORDER BY h.FechaUtc,t.Id;";
            var lista=new List<Candidato>();
            using(var q=new SqlCommand(sql,conexion,tx))
            {
                q.Parameters.Add("@Ahora",SqlDbType.DateTime2).Value=ahora;
                q.Parameters.Add("@Zona",SqlDbType.NVarChar,80).Value=HorarioTurnos.IdZona;
                q.Parameters.Add("@Limite",SqlDbType.Int).Value=limite;
                using(var r=q.ExecuteReader()) while(r.Read()) lista.Add(new Candidato
                {Turno=(int)r["Id"],Local=(int)r["BarberiaId"],Cliente=(int)r["ClienteId"],Barbero=(int)r["BarberoId"],Servicio=(int)r["ServicioId"],
                    FechaLocal=(DateTime)r["FechaHora"],FechaUtc=(DateTime)r["FechaUtc"],Programado=(DateTime)r["Programado"]});
            }
            return lista;
        }

        private static int Guardar(SqlConnection conexion,SqlTransaction tx,Candidato candidato)
        {
            const string sql=@"UPDATE dbo.RecordatoriosTurnos SET Estado=0,Intentos=0,UltimoError=NULL,
                LeaseId=NULL,LeaseHastaUtc=NULL,ClienteId=@Cliente,BarberoId=@Barbero,ServicioId=@Servicio,
                FechaTurnoUtc=@FechaUtc,ProgramadoUtc=@Programado,VenceUtc=DATEADD(HOUR,1,@Programado),ProximoIntentoUtc=@Programado
                WHERE BarberiaId=@Local AND TurnoId=@Turno AND FechaHoraLocal=@Fecha AND Estado=2 AND EnviadoUtc IS NULL;
                IF @@ROWCOUNT>0 SELECT 1;
                ELSE IF NOT EXISTS(SELECT 1 FROM dbo.RecordatoriosTurnos WHERE BarberiaId=@Local AND TurnoId=@Turno AND FechaHoraLocal=@Fecha)
                BEGIN INSERT dbo.RecordatoriosTurnos(BarberiaId,TurnoId,ClienteId,BarberoId,ServicioId,FechaHoraLocal,FechaTurnoUtc,ProgramadoUtc,VenceUtc,ProximoIntentoUtc)
                    VALUES(@Local,@Turno,@Cliente,@Barbero,@Servicio,@Fecha,@FechaUtc,@Programado,DATEADD(HOUR,1,@Programado),@Programado);SELECT 1; END
                ELSE SELECT 0;";
            using(var q=new SqlCommand(sql,conexion,tx))
            {
                q.Parameters.Add("@Local",SqlDbType.Int).Value=candidato.Local;q.Parameters.Add("@Turno",SqlDbType.Int).Value=candidato.Turno;
                q.Parameters.Add("@Cliente",SqlDbType.Int).Value=candidato.Cliente;q.Parameters.Add("@Barbero",SqlDbType.Int).Value=candidato.Barbero;
                q.Parameters.Add("@Servicio",SqlDbType.Int).Value=candidato.Servicio;q.Parameters.Add("@Fecha",SqlDbType.DateTime2).Value=candidato.FechaLocal;
                q.Parameters.Add("@FechaUtc",SqlDbType.DateTime2).Value=candidato.FechaUtc;q.Parameters.Add("@Programado",SqlDbType.DateTime2).Value=candidato.Programado;
                return (int)q.ExecuteScalar();
            }
        }

        public RecordatorioTurnoPendiente Tomar(DateTime ahoraUtc)
        {
            ValidarUtc(ahoraUtc);Guid lease=Guid.NewGuid();
            using(var conexion=ConexionDatos.CrearConexion())
            {
                conexion.Open();using(var tx=conexion.BeginTransaction(IsolationLevel.ReadCommitted))
                using(var q=new SqlCommand(@"UPDATE dbo.RecordatoriosTurnos SET Estado=3,LeaseId=NULL,LeaseHastaUtc=NULL,
                    UltimoError='IntentosAgotados' WHERE Estado=0 AND Intentos>=5 AND(LeaseHastaUtc IS NULL OR LeaseHastaUtc<@Ahora);
                    ;WITH siguiente AS(SELECT TOP(1) * FROM dbo.RecordatoriosTurnos WITH(UPDLOCK,READPAST,READCOMMITTEDLOCK)
                    WHERE Estado=0 AND Intentos<5 AND ProgramadoUtc<=@Ahora AND ProximoIntentoUtc<=@Ahora AND VenceUtc>@Ahora
                    AND(LeaseHastaUtc IS NULL OR LeaseHastaUtc<@Ahora) ORDER BY ProximoIntentoUtc,Id)
                    UPDATE siguiente SET LeaseId=@Lease,LeaseHastaUtc=DATEADD(MINUTE,5,@Ahora),Intentos=Intentos+1 OUTPUT INSERTED.Id;",conexion,tx))
                {
                    q.Parameters.Add("@Ahora",SqlDbType.DateTime2).Value=ahoraUtc;q.Parameters.Add("@Lease",SqlDbType.UniqueIdentifier).Value=lease;
                    object id=q.ExecuteScalar();tx.Commit();return id==null?null:new RecordatorioTurnoPendiente{Id=(long)id,LeaseId=lease};
                }
            }
        }

        public RecordatorioTurnoPendiente LeerVigente(RecordatorioTurnoPendiente tomado,DateTime ahoraUtc)
        {
            ValidarUtc(ahoraUtc);
            string sql=@"SELECT r.Intentos,r.BarberiaId,r.FechaHoraLocal,l.Slug,l.Nombre AS Local,c.Nombre AS Cliente,c.Email,
                b.Nombre+' '+b.Apellido AS Barbero,s.Nombre AS Servicio FROM dbo.RecordatoriosTurnos r
                INNER JOIN dbo.Turnos t ON "+Coincide+@"
                INNER JOIN dbo.Barberias l ON l.Id=t.BarberiaId AND l.Activo=1
                INNER JOIN dbo.Clientes c ON c.Id=t.ClienteId AND c.BarberiaId=t.BarberiaId AND c.Activo=1
                INNER JOIN dbo.Barberos b ON b.Id=t.BarberoId AND b.BarberiaId=t.BarberiaId AND b.Activo=1
                INNER JOIN dbo.Servicios s ON s.Id=t.ServicioId AND s.BarberiaId=t.BarberiaId AND s.Activo=1
                WHERE r.Id=@Id AND r.Estado=0 AND r.LeaseId=@Lease AND r.LeaseHastaUtc>@Ahora
                AND r.ProgramadoUtc<=@Ahora AND r.VenceUtc>@Ahora;";
            using(var conexion=ConexionDatos.CrearConexion())using(var q=new SqlCommand(sql,conexion))
            {
                q.Parameters.Add("@Id",SqlDbType.BigInt).Value=tomado.Id;q.Parameters.Add("@Lease",SqlDbType.UniqueIdentifier).Value=tomado.LeaseId;
                q.Parameters.Add("@Ahora",SqlDbType.DateTime2).Value=ahoraUtc;conexion.Open();
                using(var r=q.ExecuteReader())
                {
                    if(!r.Read() || !ReglasRegistro.EsEmailValido((string)r["Email"])) return null;
                    return new RecordatorioTurnoPendiente{Id=tomado.Id,LeaseId=tomado.LeaseId,Intentos=(int)r["Intentos"],BarberiaId=(int)r["BarberiaId"],
                        Slug=(string)r["Slug"],NombreLocal=(string)r["Local"],Cliente=(string)r["Cliente"],Email=(string)r["Email"],
                        Barbero=(string)r["Barbero"],Servicio=(string)r["Servicio"],FechaHoraLocal=(DateTime)r["FechaHoraLocal"]};
                }
            }
        }

        public void Completar(RecordatorioTurnoPendiente correo,int estado,DateTime ahoraUtc,string error=null)
        {
            ValidarUtc(ahoraUtc);if(estado<0 || estado>3) throw new ArgumentOutOfRangeException(nameof(estado));
            using(var conexion=ConexionDatos.CrearConexion())using(var q=new SqlCommand(@"UPDATE dbo.RecordatoriosTurnos SET Estado=@Estado,
                EnviadoUtc=CASE WHEN @Estado=1 THEN @Ahora ELSE EnviadoUtc END,
                ProximoIntentoUtc=DATEADD(MINUTE,Intentos*2,@Ahora),LeaseId=NULL,LeaseHastaUtc=NULL,UltimoError=@Error
                WHERE Id=@Id AND LeaseId=@Lease AND Estado=0;",conexion))
            {
                q.Parameters.Add("@Id",SqlDbType.BigInt).Value=correo.Id;q.Parameters.Add("@Lease",SqlDbType.UniqueIdentifier).Value=correo.LeaseId;
                q.Parameters.Add("@Ahora",SqlDbType.DateTime2).Value=ahoraUtc;q.Parameters.Add("@Estado",SqlDbType.TinyInt).Value=estado;
                q.Parameters.Add("@Error",SqlDbType.VarChar,80).Value=(object)error??DBNull.Value;conexion.Open();q.ExecuteNonQuery();
            }
        }
        private static void ValidarUtc(DateTime ahora){if(ahora.Kind!=DateTimeKind.Utc)throw new ArgumentException("La fecha debe estar en UTC.");}
    }
}
