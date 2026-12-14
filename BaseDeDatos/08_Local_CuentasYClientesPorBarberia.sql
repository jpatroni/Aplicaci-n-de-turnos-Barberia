-- Ejecutar en BarberiaDB LOCAL. No ejecutar en el hosting.
-- Requiere la asignacion previa de barberias y el esquema del archivo 07.
-- Conserva las fichas y cuentas existentes. No asigna una barberia por defecto.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'BarberiaDB'
    THROW 51000, 'Selecciona la base local BarberiaDB antes de ejecutar este archivo.', 1;

IF COL_LENGTH(N'dbo.Usuarios', N'BarberiaId') IS NULL
    OR COL_LENGTH(N'dbo.Clientes', N'BarberiaId') IS NULL
    THROW 51001, 'Primero prepara las barberias de cuentas y clientes.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (
        SELECT 1 FROM dbo.Clientes c WITH (UPDLOCK, HOLDLOCK)
        LEFT JOIN dbo.Barberias b WITH (HOLDLOCK) ON b.Id = c.BarberiaId
        WHERE c.BarberiaId IS NULL OR b.Id IS NULL
    )
        THROW 51002, 'Hay fichas sin una barberia valida. Revisa esos datos primero.', 1;

    IF EXISTS (
        SELECT 1 FROM dbo.Usuarios u WITH (UPDLOCK, HOLDLOCK)
        LEFT JOIN dbo.Clientes c WITH (HOLDLOCK) ON c.Id = u.ClienteId
        LEFT JOIN dbo.Barberias b WITH (HOLDLOCK) ON b.Id = u.BarberiaId
        WHERE u.Perfil NOT IN (1, 2, 3, 4)
           OR (u.Perfil IN (1, 2, 3) AND (u.BarberiaId IS NULL OR b.Id IS NULL))
           OR (u.Perfil = 4 AND u.BarberiaId IS NOT NULL)
           OR (u.Perfil = 1 AND (u.ClienteId IS NULL OR c.Id IS NULL OR c.BarberiaId <> u.BarberiaId))
           OR (u.Perfil IN (2, 3, 4) AND u.ClienteId IS NOT NULL)
    )
        THROW 51003, 'Hay cuentas con perfil, barberia o ficha incompatibles. Revisa esos datos primero.', 1;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Clientes') AND name = N'UX_Clientes_Barberia_Id')
        CREATE UNIQUE INDEX UX_Clientes_Barberia_Id ON dbo.Clientes(BarberiaId, Id);

    -- No admite cuentas sin barberia, salvo TotalManager, que es global.
    IF OBJECT_ID(N'dbo.CK_Usuarios_Perfil', N'C') IS NOT NULL
        ALTER TABLE dbo.Usuarios DROP CONSTRAINT CK_Usuarios_Perfil;
    ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT CK_Usuarios_Perfil
        CHECK (Perfil IN (1, 2, 3, 4));

    IF OBJECT_ID(N'dbo.CK_Usuarios_PerfilCliente', N'C') IS NOT NULL
        ALTER TABLE dbo.Usuarios DROP CONSTRAINT CK_Usuarios_PerfilCliente;
    ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT CK_Usuarios_PerfilCliente
        CHECK ((Perfil = 1 AND ClienteId IS NOT NULL)
            OR (Perfil IN (2, 3, 4) AND ClienteId IS NULL));

    IF OBJECT_ID(N'dbo.CK_Usuarios_PerfilBarberia', N'C') IS NOT NULL
        ALTER TABLE dbo.Usuarios DROP CONSTRAINT CK_Usuarios_PerfilBarberia;
    ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT CK_Usuarios_PerfilBarberia
        CHECK ((Perfil IN (1, 2, 3) AND BarberiaId IS NOT NULL)
            OR (Perfil = 4 AND BarberiaId IS NULL));

    -- CHECK evita el NULL; esta relacion comprueba que la barberia exista.
    IF OBJECT_ID(N'dbo.FK_Clientes_Barberias', N'F') IS NULL
        ALTER TABLE dbo.Clientes WITH CHECK ADD CONSTRAINT FK_Clientes_Barberias
            FOREIGN KEY (BarberiaId) REFERENCES dbo.Barberias(Id);
    IF OBJECT_ID(N'dbo.FK_Usuarios_Barberias', N'F') IS NULL
        ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT FK_Usuarios_Barberias
            FOREIGN KEY (BarberiaId) REFERENCES dbo.Barberias(Id);
    IF OBJECT_ID(N'dbo.CK_Clientes_BarberiaObligatoria', N'C') IS NULL
        ALTER TABLE dbo.Clientes WITH CHECK ADD CONSTRAINT CK_Clientes_BarberiaObligatoria
            CHECK (BarberiaId IS NOT NULL);

    -- SQL rechaza una cuenta enlazada con una ficha de otro local.
    IF OBJECT_ID(N'dbo.FK_Usuarios_ClienteBarberia', N'F') IS NULL
        ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT FK_Usuarios_ClienteBarberia
            FOREIGN KEY (BarberiaId, ClienteId) REFERENCES dbo.Clientes(BarberiaId, Id);

    ALTER TABLE dbo.Clientes WITH CHECK CHECK CONSTRAINT
        FK_Clientes_Barberias, CK_Clientes_BarberiaObligatoria;
    ALTER TABLE dbo.Usuarios WITH CHECK CHECK CONSTRAINT
        FK_Usuarios_Barberias, FK_Usuarios_ClienteBarberia,
        CK_Usuarios_Perfil, CK_Usuarios_PerfilCliente, CK_Usuarios_PerfilBarberia;

    COMMIT TRANSACTION;
    PRINT 'Cuentas y fichas verificadas por barberia.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
