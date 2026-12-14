-- Ejecutar en BarberiaDB LOCAL. No ejecutar en el hosting.
-- Slug es el nombre publico del local en /b/{slug}/registro.
-- No habilita consultas de datos privados ni modifica fichas o cuentas.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'BarberiaDB'
    THROW 51000, 'Selecciona la base local BarberiaDB antes de ejecutar este archivo.', 1;
IF OBJECT_ID(N'dbo.Barberias', N'U') IS NULL
    THROW 51001, 'Primero prepara la tabla de barberias.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.Barberias', N'Slug') IS NULL
        ALTER TABLE dbo.Barberias ADD Slug NVARCHAR(80) NULL;

    EXEC sys.sp_executesql N'
        -- Conserva los enlaces existentes. BarberUP recibe su nombre de marca
        -- solo si identifica un unico local y ese enlace aun no esta ocupado.
        IF (SELECT COUNT(*) FROM dbo.Barberias WHERE Nombre = N''BarberUP'' AND Slug IS NULL) = 1
            AND NOT EXISTS (SELECT 1 FROM dbo.Barberias WHERE Slug = N''barberup'')
            UPDATE dbo.Barberias SET Slug = N''barberup'' WHERE Nombre = N''BarberUP'' AND Slug IS NULL;

        UPDATE dbo.Barberias
        SET Slug = N''barberia-'' + CONVERT(NVARCHAR(11), Id)
        WHERE Slug IS NULL;

        IF OBJECT_ID(N''dbo.CK_Barberias_Slug'', N''C'') IS NULL
            ALTER TABLE dbo.Barberias WITH CHECK ADD CONSTRAINT CK_Barberias_Slug CHECK (
                Slug IS NULL OR (
                    DATALENGTH(Slug) > 0
                    AND Slug COLLATE Latin1_General_100_BIN2 NOT LIKE N''%[^a-z0-9-]%''
                    AND LEFT(Slug, 1) <> N''-'' AND RIGHT(Slug, 1) <> N''-''
                    AND CHARINDEX(N''--'', Slug) = 0
                )
            );
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''dbo.Barberias'') AND name = N''UX_Barberias_Slug'')
            CREATE UNIQUE INDEX UX_Barberias_Slug ON dbo.Barberias(Slug) WHERE Slug IS NOT NULL;

        ALTER TABLE dbo.Barberias WITH CHECK CHECK CONSTRAINT CK_Barberias_Slug;
    ';

    COMMIT TRANSACTION;
    PRINT 'Enlaces de registro preparados por barberia.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
