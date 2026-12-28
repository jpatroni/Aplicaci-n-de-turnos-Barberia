-- Esquema local de recuperación y cola de correos. No ejecutar en el hosting.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'BarberiaDB'
    THROW 51000,'Selecciona BarberiaDB local antes de ejecutar este archivo.',1;
IF COL_LENGTH(N'dbo.Usuarios',N'BarberiaId') IS NULL
    THROW 51001,'Primero prepara el esquema multitenant.',1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF COL_LENGTH(N'dbo.Usuarios',N'VersionCredenciales') IS NULL
        ALTER TABLE dbo.Usuarios ADD VersionCredenciales INT NOT NULL
            CONSTRAINT DF_Usuarios_VersionCredenciales DEFAULT(0) WITH VALUES;
    IF OBJECT_ID(N'dbo.RecuperacionesContrasena',N'U') IS NULL
        CREATE TABLE dbo.RecuperacionesContrasena(
            Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
            UsuarioId INT NOT NULL REFERENCES dbo.Usuarios(Id),
            BarberiaId INT NULL REFERENCES dbo.Barberias(Id),
            EmailRegistrado NVARCHAR(254) NOT NULL,
            VersionCredenciales INT NOT NULL,
            Nonce BINARY(32) NOT NULL,
            TokenHash BINARY(32) NOT NULL,
            CreadaUtc DATETIME2 NOT NULL,
            VenceUtc DATETIME2 NOT NULL,
            UsadaUtc DATETIME2 NULL,
            SolicitadaPor INT NULL REFERENCES dbo.Usuarios(Id),
            CONSTRAINT CK_Recuperacion_Vigencia CHECK(VenceUtc>CreadaUtc)
        );
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RecuperacionesContrasena') AND name=N'IX_Recuperaciones_UsuarioFecha')
        CREATE INDEX IX_Recuperaciones_UsuarioFecha ON dbo.RecuperacionesContrasena(UsuarioId,CreadaUtc);
    IF OBJECT_ID(N'dbo.IntentosRecuperacion',N'U') IS NULL
        CREATE TABLE dbo.IntentosRecuperacion(
            Id BIGINT IDENTITY PRIMARY KEY, OrigenHash BINARY(32) NOT NULL, CreadaUtc DATETIME2 NOT NULL
        );
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IntentosRecuperacion') AND name=N'IX_IntentosRecuperacion_OrigenFecha')
        CREATE INDEX IX_IntentosRecuperacion_OrigenFecha ON dbo.IntentosRecuperacion(OrigenHash,CreadaUtc);
    IF OBJECT_ID(N'dbo.CorreosRecuperacion',N'U') IS NULL
        CREATE TABLE dbo.CorreosRecuperacion(
            Id BIGINT IDENTITY PRIMARY KEY,
            RecuperacionId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.RecuperacionesContrasena(Id),
            Tipo TINYINT NOT NULL,
            Estado TINYINT NOT NULL DEFAULT(0),
            Intentos INT NOT NULL DEFAULT(0),
            ProximoIntentoUtc DATETIME2 NOT NULL,
            LeaseId UNIQUEIDENTIFIER NULL,
            LeaseHastaUtc DATETIME2 NULL,
            EnviadoUtc DATETIME2 NULL,
            UltimoError VARCHAR(80) NULL,
            CONSTRAINT UX_CorreosRecuperacion UNIQUE(RecuperacionId,Tipo),
            CONSTRAINT CK_CorreosRecuperacion_Tipo CHECK(Tipo IN(1,2)),
            CONSTRAINT CK_CorreosRecuperacion_Estado CHECK(Estado IN(0,1,2,3))
        );
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.CorreosRecuperacion') AND name=N'IX_CorreosRecuperacion_Pendientes')
        CREATE INDEX IX_CorreosRecuperacion_Pendientes ON dbo.CorreosRecuperacion(Estado,ProximoIntentoUtc,LeaseHastaUtc);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
