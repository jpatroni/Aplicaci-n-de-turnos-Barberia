-- Ejecutar despues de 02_Actualizar.sql en la base del hosting. No activa envios.
-- Estado del programador. No habilita canales ni modifica cuentas o turnos.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N'db_ad2132_barberup'
    THROW 51000,'Selecciona db_ad2132_barberup antes de ejecutar este archivo.',1;
IF OBJECT_ID(N'dbo.ConfiguracionBarberias',N'U') IS NULL
    OR OBJECT_ID(N'dbo.RecordatoriosWhatsApp',N'U') IS NULL
    OR OBJECT_ID(N'dbo.CorreosRecuperacion',N'U') IS NULL
    THROW 51001,'Primero prepara los esquemas de cuentas y avisos.',1;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Bloqueo INT;
    EXEC @Bloqueo=sys.sp_getapplock @Resource=N'BarberUP:ProgramadorAvisos:Esquema:v1',
        @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @Bloqueo<0 THROW 51002,'Otra preparacion del programador esta en curso.',1;
    IF OBJECT_ID(N'dbo.ProgramadorAvisosEstado',N'U') IS NULL
        CREATE TABLE dbo.ProgramadorAvisosEstado(
            Id TINYINT NOT NULL CONSTRAINT PK_ProgramadorAvisosEstado PRIMARY KEY,
            ReservaId UNIQUEIDENTIFIER NULL,
            ReservaHastaUtc DATETIME2(3) NULL,
            ProximaEjecucionUtc DATETIME2(3) NOT NULL,
            UltimaTarea VARCHAR(64) NOT NULL,
            UltimoEstado TINYINT NOT NULL,
            CONSTRAINT CK_ProgramadorAvisos_Id CHECK(Id=1),
            CONSTRAINT CK_ProgramadorAvisos_Estado CHECK(UltimoEstado IN(0,1,2))
        );
    IF NOT EXISTS(SELECT 1 FROM dbo.ProgramadorAvisosEstado WHERE Id=1)
        INSERT dbo.ProgramadorAvisosEstado(Id,ProximaEjecucionUtc,UltimaTarea,UltimoEstado)
            VALUES(1,'20000101','',0);
    IF OBJECT_ID(N'dbo.ProgramadorAvisosFirmas',N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ProgramadorAvisosFirmas(
            Huella BINARY(32) NOT NULL CONSTRAINT PK_ProgramadorAvisosFirmas PRIMARY KEY,
            VenceUtc DATETIME2(3) NOT NULL
        );
        CREATE INDEX IX_ProgramadorAvisosFirmas_Vence ON dbo.ProgramadorAvisosFirmas(VenceUtc);
    END;
    COMMIT;
    PRINT N'Programador preparado. Los envios requieren configuracion y activacion separadas.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
