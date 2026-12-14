-- Ejecutar en BarberiaDB LOCAL, despues de asignar BarberiaId
-- a Clientes, Barberos y Servicios. No ejecutar en el hosting.
-- Conserva los turnos existentes e infiere su barberia por sus relaciones.
-- Si encuentra datos de distintas barberias, deshace toda la migracion.
-- Se puede ejecutar nuevamente sin duplicar columnas ni restricciones.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'BarberiaDB'
    THROW 51000, 'Selecciona la base local BarberiaDB antes de ejecutar este archivo.', 1;

IF OBJECT_ID(N'dbo.Barberias', N'U') IS NULL
    OR OBJECT_ID(N'dbo.Turnos', N'U') IS NULL
    OR COL_LENGTH(N'dbo.Clientes', N'BarberiaId') IS NULL
    OR COL_LENGTH(N'dbo.Barberos', N'BarberiaId') IS NULL
    OR COL_LENGTH(N'dbo.Servicios', N'BarberiaId') IS NULL
    THROW 51001, 'Primero prepara las barberias de clientes, barberos y servicios.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Bloquea las relaciones durante la comprobacion y el cambio de esquema.
    IF EXISTS (
        SELECT 1
        FROM dbo.Turnos t WITH (UPDLOCK, HOLDLOCK)
        LEFT JOIN dbo.Clientes c WITH (HOLDLOCK) ON c.Id = t.ClienteId
        LEFT JOIN dbo.Barberos b WITH (HOLDLOCK) ON b.Id = t.BarberoId
        LEFT JOIN dbo.Servicios s WITH (HOLDLOCK) ON s.Id = t.ServicioId
        LEFT JOIN dbo.Barberias local WITH (HOLDLOCK) ON local.Id = c.BarberiaId
        WHERE c.BarberiaId IS NULL OR b.BarberiaId IS NULL OR s.BarberiaId IS NULL
           OR local.Id IS NULL
           OR c.BarberiaId <> b.BarberiaId OR c.BarberiaId <> s.BarberiaId
    )
        THROW 51002, 'Hay turnos sin barberia o con relaciones de distintas barberias. Revisa esos datos primero.', 1;

    IF COL_LENGTH(N'dbo.Turnos', N'BarberiaId') IS NULL
        ALTER TABLE dbo.Turnos ADD BarberiaId INT NULL;

    -- Este lote se compila despues de crear la columna, para evitar el error 207.
    EXEC sys.sp_executesql N'
        IF EXISTS (
            SELECT 1
            FROM dbo.Turnos t
            INNER JOIN dbo.Clientes c ON c.Id = t.ClienteId
            WHERE t.BarberiaId IS NOT NULL AND t.BarberiaId <> c.BarberiaId
        )
            THROW 51003, ''Hay turnos con una barberia distinta de sus participantes.'', 1;

        UPDATE t
        SET BarberiaId = c.BarberiaId
        FROM dbo.Turnos t
        INNER JOIN dbo.Clientes c ON c.Id = t.ClienteId
        WHERE t.BarberiaId IS NULL;

        IF EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N''dbo.Turnos'')
              AND name = N''BarberiaId'' AND is_nullable = 1
        )
            ALTER TABLE dbo.Turnos ALTER COLUMN BarberiaId INT NOT NULL;

        -- SQL necesita claves unicas para validar tambien la barberia de cada relacion.
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''dbo.Clientes'') AND name = N''UX_Clientes_Barberia_Id'')
            CREATE UNIQUE INDEX UX_Clientes_Barberia_Id ON dbo.Clientes(BarberiaId, Id);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''dbo.Barberos'') AND name = N''UX_Barberos_Barberia_Id'')
            CREATE UNIQUE INDEX UX_Barberos_Barberia_Id ON dbo.Barberos(BarberiaId, Id);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''dbo.Servicios'') AND name = N''UX_Servicios_Barberia_Id'')
            CREATE UNIQUE INDEX UX_Servicios_Barberia_Id ON dbo.Servicios(BarberiaId, Id);

        IF OBJECT_ID(N''dbo.FK_Turnos_Barberias'', N''F'') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_Barberias
                FOREIGN KEY (BarberiaId) REFERENCES dbo.Barberias(Id);
        IF OBJECT_ID(N''dbo.FK_Turnos_ClienteBarberia'', N''F'') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_ClienteBarberia
                FOREIGN KEY (BarberiaId, ClienteId) REFERENCES dbo.Clientes(BarberiaId, Id);
        IF OBJECT_ID(N''dbo.FK_Turnos_BarberoBarberia'', N''F'') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_BarberoBarberia
                FOREIGN KEY (BarberiaId, BarberoId) REFERENCES dbo.Barberos(BarberiaId, Id);
        IF OBJECT_ID(N''dbo.FK_Turnos_ServicioBarberia'', N''F'') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_ServicioBarberia
                FOREIGN KEY (BarberiaId, ServicioId) REFERENCES dbo.Servicios(BarberiaId, Id);

        ALTER TABLE dbo.Turnos WITH CHECK CHECK CONSTRAINT
            FK_Turnos_Barberias, FK_Turnos_ClienteBarberia,
            FK_Turnos_BarberoBarberia, FK_Turnos_ServicioBarberia;
    ';

    COMMIT TRANSACTION;
    PRINT 'Turnos vinculados a su barberia y relaciones verificadas correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
