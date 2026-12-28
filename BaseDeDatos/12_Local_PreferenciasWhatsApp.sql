-- Solo BarberiaDB local. No activa WhatsApp ni autoriza a clientes existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'BarberiaDB'
    THROW 51000,'Selecciona BarberiaDB local antes de ejecutar este archivo.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Clientes') AND name=N'UX_Clientes_Barberia_Id')
    THROW 51001,'Primero aplica las relaciones multitenant de cuentas y clientes (script 08).',1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Usuarios') AND name=N'UX_Usuarios_Barberia_Id')
        CREATE UNIQUE INDEX UX_Usuarios_Barberia_Id ON dbo.Usuarios(BarberiaId,Id);
    IF OBJECT_ID(N'dbo.PreferenciasWhatsAppClientes',N'U') IS NULL
        CREATE TABLE dbo.PreferenciasWhatsAppClientes(
            BarberiaId INT NOT NULL,
            ClienteId INT NOT NULL,
            UsuarioId INT NOT NULL,
            Telefono VARCHAR(15) NOT NULL,
            PermiteRecordatorios BIT NOT NULL,
            VersionConsentimiento VARCHAR(40) NOT NULL,
            ConsentimientoUtc DATETIME2 NULL,
            RetiradoUtc DATETIME2 NULL,
            ActualizadaUtc DATETIME2 NOT NULL,
            CONSTRAINT PK_PreferenciasWhatsApp PRIMARY KEY(BarberiaId,ClienteId),
            CONSTRAINT FK_PreferenciasWhatsApp_Cliente FOREIGN KEY(BarberiaId,ClienteId) REFERENCES dbo.Clientes(BarberiaId,Id),
            CONSTRAINT FK_PreferenciasWhatsApp_Usuario FOREIGN KEY(BarberiaId,UsuarioId) REFERENCES dbo.Usuarios(BarberiaId,Id),
            CONSTRAINT CK_PreferenciasWhatsApp_Estado CHECK(
                (PermiteRecordatorios=1 AND ConsentimientoUtc IS NOT NULL AND RetiradoUtc IS NULL
                    AND LEN(Telefono) BETWEEN 7 AND 15 AND LEFT(Telefono,1)<>'0'
                    AND Telefono COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%')
                OR (PermiteRecordatorios=0 AND Telefono='' AND RetiradoUtc IS NOT NULL))
        );
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
