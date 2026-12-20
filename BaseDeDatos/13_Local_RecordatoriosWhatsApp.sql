-- Solo BarberiaDB local. Prepara una cola independiente: no programa ni envía mensajes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N'BarberiaDB'
    THROW 51000,'Selecciona BarberiaDB local antes de ejecutar este archivo.',1;
IF OBJECT_ID(N'dbo.PreferenciasWhatsAppClientes',N'U') IS NULL
    OR COL_LENGTH(N'dbo.Turnos',N'AgendaActualizadaUtc') IS NULL
    THROW 51001,'Primero aplica los scripts locales 11 y 12.',1;
IF NOT EXISTS(SELECT 1 FROM sys.time_zone_info WHERE name=N'Argentina Standard Time')
    THROW 51002,'SQL Server necesita la zona horaria Argentina Standard Time.',1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.RecordatoriosWhatsApp',N'U') IS NULL
        CREATE TABLE dbo.RecordatoriosWhatsApp(
            Id BIGINT IDENTITY PRIMARY KEY,
            BarberiaId INT NOT NULL,
            TurnoId INT NOT NULL,
            ClienteId INT NOT NULL,
            BarberoId INT NOT NULL,
            ServicioId INT NOT NULL,
            FechaHoraLocal DATETIME2 NOT NULL,
            FechaTurnoUtc DATETIME2 NOT NULL,
            ProgramadoUtc DATETIME2 NOT NULL,
            VenceUtc DATETIME2 NOT NULL,
            Estado TINYINT NOT NULL DEFAULT(0),
            LeaseId UNIQUEIDENTIFIER NULL,
            LeaseHastaUtc DATETIME2 NULL,
            InicioEnvioUtc DATETIME2 NULL,
            AceptadoUtc DATETIME2 NULL,
            IdMensaje NVARCHAR(512) NULL,
            UltimoError VARCHAR(80) NULL,
            CONSTRAINT FK_RecordatorioWA_Turno FOREIGN KEY(BarberiaId,TurnoId) REFERENCES dbo.Turnos(BarberiaId,Id),
            CONSTRAINT FK_RecordatorioWA_Cliente FOREIGN KEY(BarberiaId,ClienteId) REFERENCES dbo.Clientes(BarberiaId,Id),
            CONSTRAINT FK_RecordatorioWA_Barbero FOREIGN KEY(BarberiaId,BarberoId) REFERENCES dbo.Barberos(BarberiaId,Id),
            CONSTRAINT FK_RecordatorioWA_Servicio FOREIGN KEY(BarberiaId,ServicioId) REFERENCES dbo.Servicios(BarberiaId,Id),
            CONSTRAINT UX_RecordatorioWA_TurnoFecha UNIQUE(BarberiaId,TurnoId,FechaHoraLocal),
            CONSTRAINT CK_RecordatorioWA_Estado CHECK(Estado IN(0,1,2,3,4,5)),
            CONSTRAINT CK_RecordatorioWA_Inicio CHECK(
                (Estado IN(0,2) AND InicioEnvioUtc IS NULL)
                OR (Estado IN(1,3,4,5) AND InicioEnvioUtc IS NOT NULL)),
            CONSTRAINT CK_RecordatorioWA_Aceptado CHECK(Estado<>1 OR (AceptadoUtc IS NOT NULL AND IdMensaje IS NOT NULL)),
            CONSTRAINT CK_RecordatorioWA_Ventana CHECK(ProgramadoUtc=DATEADD(HOUR,-24,FechaTurnoUtc) AND VenceUtc=DATEADD(HOUR,1,ProgramadoUtc))
        );
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RecordatoriosWhatsApp') AND name=N'IX_RecordatorioWA_Pendientes')
        CREATE INDEX IX_RecordatorioWA_Pendientes ON dbo.RecordatoriosWhatsApp(BarberiaId,Estado,ProgramadoUtc,LeaseHastaUtc);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
