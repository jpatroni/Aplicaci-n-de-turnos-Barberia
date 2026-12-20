-- Solo BarberiaDB local. No envía mensajes ni cambia reservas existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'BarberiaDB'
    THROW 51000,'Selecciona BarberiaDB local antes de ejecutar este archivo.',1;
IF COL_LENGTH(N'dbo.Turnos',N'BarberiaId') IS NULL
    THROW 51001,'Primero prepara las relaciones multitenant de turnos.',1;
IF NOT EXISTS(SELECT 1 FROM sys.time_zone_info WHERE name=N'Argentina Standard Time')
    THROW 51002,'SQL Server necesita la zona horaria Argentina Standard Time.',1;
BEGIN TRY
    BEGIN TRANSACTION;
    -- Las reservas antiguas quedan NULL: no se inventa una fecha de creación.
    IF COL_LENGTH(N'dbo.Turnos',N'AgendaActualizadaUtc') IS NULL
        ALTER TABLE dbo.Turnos ADD AgendaActualizadaUtc DATETIME2 NULL
            CONSTRAINT DF_Turnos_AgendaActualizadaUtc DEFAULT(SYSUTCDATETIME());
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Turnos') AND name=N'UX_Turnos_Barberia_Id')
        CREATE UNIQUE INDEX UX_Turnos_Barberia_Id ON dbo.Turnos(BarberiaId,Id);
    IF OBJECT_ID(N'dbo.RecordatoriosTurnos',N'U') IS NULL
        CREATE TABLE dbo.RecordatoriosTurnos(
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
            Intentos INT NOT NULL DEFAULT(0),
            ProximoIntentoUtc DATETIME2 NOT NULL,
            LeaseId UNIQUEIDENTIFIER NULL,
            LeaseHastaUtc DATETIME2 NULL,
            EnviadoUtc DATETIME2 NULL,
            UltimoError VARCHAR(80) NULL,
            CONSTRAINT FK_Recordatorio_Turno FOREIGN KEY(BarberiaId,TurnoId) REFERENCES dbo.Turnos(BarberiaId,Id),
            CONSTRAINT FK_Recordatorio_Cliente FOREIGN KEY(BarberiaId,ClienteId) REFERENCES dbo.Clientes(BarberiaId,Id),
            CONSTRAINT FK_Recordatorio_Barbero FOREIGN KEY(BarberiaId,BarberoId) REFERENCES dbo.Barberos(BarberiaId,Id),
            CONSTRAINT FK_Recordatorio_Servicio FOREIGN KEY(BarberiaId,ServicioId) REFERENCES dbo.Servicios(BarberiaId,Id),
            CONSTRAINT UX_Recordatorio_TurnoFecha UNIQUE(BarberiaId,TurnoId,FechaHoraLocal),
            CONSTRAINT CK_Recordatorio_Estado CHECK(Estado IN(0,1,2,3)),
            CONSTRAINT CK_Recordatorio_Intentos CHECK(Intentos BETWEEN 0 AND 5),
            CONSTRAINT CK_Recordatorio_Ventana CHECK(ProgramadoUtc=DATEADD(HOUR,-24,FechaTurnoUtc) AND VenceUtc=DATEADD(HOUR,1,ProgramadoUtc))
        );
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RecordatoriosTurnos') AND name=N'IX_Recordatorios_Pendientes')
        CREATE INDEX IX_Recordatorios_Pendientes ON dbo.RecordatoriosTurnos(Estado,ProximoIntentoUtc,LeaseHastaUtc);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
