using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    public sealed class ProgramadorAvisosDatos
    {
        public InicioProgramadorAvisos IntentarIniciar(byte[] huellaFirma, DateTime venceUtc)
        {
            if (huellaFirma == null || huellaFirma.Length != 32 || venceUtc.Kind != DateTimeKind.Utc)
                throw new ArgumentException("La autorizacion del programador no es valida.");
            Guid reserva = Guid.NewGuid();
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                using (var q = new SqlCommand(@"SET NOCOUNT ON;
                    DECLARE @Bloqueo INT, @Ahora DATETIME2(3)=SYSUTCDATETIME();
                    EXEC @Bloqueo=sys.sp_getapplock @Resource=N'BarberUP:ProgramadorAvisos:v1',
                        @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=3000;
                    IF @Bloqueo<0 THROW 51010,'El programador esta ocupado.',1;
                    IF @Vence<=@Ahora OR @Vence>DATEADD(MINUTE,10,@Ahora)
                        THROW 51011,'La autorizacion del programador vencio o no es valida.',1;
                    DELETE TOP(500) FROM dbo.ProgramadorAvisosFirmas WHERE VenceUtc<=@Ahora;
                    DECLARE @Repetido BIT=0, @Permitido BIT=0, @Cursor VARCHAR(64);
                    IF EXISTS(SELECT 1 FROM dbo.ProgramadorAvisosFirmas WHERE Huella=@Huella)
                        SET @Repetido=1;
                    ELSE
                    BEGIN
                        INSERT dbo.ProgramadorAvisosFirmas(Huella,VenceUtc) VALUES(@Huella,@Vence);
                        SELECT @Cursor=UltimaTarea FROM dbo.ProgramadorAvisosEstado WITH(UPDLOCK,HOLDLOCK) WHERE Id=1;
                        IF @Cursor IS NULL THROW 51012,'Falta preparar el estado del programador.',1;
                        UPDATE dbo.ProgramadorAvisosEstado SET ReservaId=@Reserva,
                            ReservaHastaUtc=DATEADD(MINUTE,4,@Ahora),ProximaEjecucionUtc=DATEADD(SECOND,60,@Ahora),UltimoEstado=0
                            WHERE Id=1 AND ProximaEjecucionUtc<=@Ahora
                                AND (ReservaId IS NULL OR ReservaHastaUtc<=@Ahora);
                        IF @@ROWCOUNT=1 SET @Permitido=1;
                    END;
                    SELECT @Permitido,@Repetido,COALESCE(@Cursor,'');", conexion, tx) { CommandTimeout = 10 })
                {
                    q.Parameters.Add("@Huella", SqlDbType.Binary, 32).Value = huellaFirma;
                    q.Parameters.Add("@Vence", SqlDbType.DateTime2).Value = venceUtc;
                    q.Parameters.Add("@Reserva", SqlDbType.UniqueIdentifier).Value = reserva;
                    InicioProgramadorAvisos inicio;
                    using (var r = q.ExecuteReader())
                    {
                        if (!r.Read()) throw new InvalidOperationException("No se pudo reservar el programador.");
                        bool permitido = r.GetBoolean(0);
                        inicio = new InicioProgramadorAvisos(permitido, r.GetBoolean(1), permitido ? reserva : Guid.Empty, r.GetString(2));
                    }
                    tx.Commit();
                    return inicio;
                }
            }
        }

        public void Finalizar(Guid reservaId, string ultimaTarea, bool huboError)
        {
            if (reservaId == Guid.Empty || ultimaTarea == null
                || !Regex.IsMatch(ultimaTarea, @"\A(?:recuperacion|recordatorios|configuracion-whatsapp|whatsapp:[1-9][0-9]{0,9})?\z"))
                throw new ArgumentException("El resultado del programador no es valido.");
            using (var conexion = ConexionDatos.CrearConexion())
            using (var q = new SqlCommand(@"UPDATE dbo.ProgramadorAvisosEstado SET ReservaId=NULL,ReservaHastaUtc=NULL,
                UltimaTarea=@Cursor,UltimoEstado=@Estado WHERE Id=1 AND ReservaId=@Reserva;", conexion) { CommandTimeout = 10 })
            {
                q.Parameters.Add("@Reserva", SqlDbType.UniqueIdentifier).Value = reservaId;
                q.Parameters.Add("@Cursor", SqlDbType.VarChar, 64).Value = ultimaTarea;
                q.Parameters.Add("@Estado", SqlDbType.TinyInt).Value = huboError ? 2 : 1;
                conexion.Open();
                q.ExecuteNonQuery();
            }
        }
    }
}
