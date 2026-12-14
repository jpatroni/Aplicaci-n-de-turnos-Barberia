-- Preparacion inicial de la base de BarberUP en SmarterASP.
-- Ejecutar el archivo completo en SSMS, conectado al servidor del hosting.
-- Crea las cinco tablas; no copia cuentas, clientes ni turnos locales.
-- Se puede volver a ejecutar: las tablas existentes se conservan.

USE [db_ad2132_barberup];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

-- Evita crear las tablas en otra base si el USE anterior no se pudo ejecutar.
IF DB_NAME() <> N'db_ad2132_barberup'
    THROW 51000, 'Selecciona la base db_ad2132_barberup antes de ejecutar este archivo.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Servicios', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Servicios
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Servicios PRIMARY KEY,
            Nombre NVARCHAR(100) NOT NULL,
            Precio DECIMAL(10,2) NOT NULL,
            DuracionMinutos INT NOT NULL,
            Activo BIT NOT NULL CONSTRAINT DF_Servicios_Activo DEFAULT (1)
        );
    END;

    IF OBJECT_ID(N'dbo.Clientes', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Clientes
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY,
            Nombre NVARCHAR(100) NOT NULL,
            Apellido NVARCHAR(100) NOT NULL,
            Telefono NVARCHAR(30) NOT NULL,
            Email NVARCHAR(254) NOT NULL,
            Activo BIT NOT NULL CONSTRAINT DF_Clientes_Activo DEFAULT (1)
        );
    END;

    IF OBJECT_ID(N'dbo.Barberos', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Barberos
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Barberos PRIMARY KEY,
            Nombre NVARCHAR(100) NOT NULL,
            Apellido NVARCHAR(100) NOT NULL,
            Especialidad NVARCHAR(100) NULL,
            Descripcion NVARCHAR(MAX) NULL,
            FotoUrl NVARCHAR(500) NULL,
            Activo BIT NOT NULL CONSTRAINT DF_Barberos_Activo DEFAULT (1)
        );
    END;

    IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Usuarios
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
            EmailAcceso NVARCHAR(254) NOT NULL CONSTRAINT UQ_Usuarios_EmailAcceso UNIQUE,
            Perfil INT NOT NULL,
            ClienteId INT NULL,
            PasswordHash NVARCHAR(255) NOT NULL,

            CONSTRAINT FK_Usuarios_Clientes FOREIGN KEY (ClienteId)
                REFERENCES dbo.Clientes(Id),
            CONSTRAINT CK_Usuarios_Perfil CHECK (Perfil IN (1, 2, 3)),
            -- 1 = Cliente con ficha; 2 = Administrador; 3 = Recepcionista.
            CONSTRAINT CK_Usuarios_PerfilCliente CHECK
            (
                (Perfil = 1 AND ClienteId IS NOT NULL)
                OR (Perfil IN (2, 3) AND ClienteId IS NULL)
            )
        );
    END;

    IF OBJECT_ID(N'dbo.Turnos', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Turnos
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Turnos PRIMARY KEY,
            ClienteId INT NOT NULL,
            BarberoId INT NOT NULL,
            ServicioId INT NOT NULL,
            FechaHora DATETIME2 NOT NULL,
            Estado NVARCHAR(20) NOT NULL
                CONSTRAINT DF_Turnos_Estado DEFAULT (N'Confirmado'),

            CONSTRAINT FK_Turnos_Clientes FOREIGN KEY (ClienteId)
                REFERENCES dbo.Clientes(Id),
            CONSTRAINT FK_Turnos_Barberos FOREIGN KEY (BarberoId)
                REFERENCES dbo.Barberos(Id),
            CONSTRAINT FK_Turnos_Servicios FOREIGN KEY (ServicioId)
                REFERENCES dbo.Servicios(Id),
            CONSTRAINT CK_Turnos_Estado CHECK
                (Estado IN (N'Confirmado', N'Cancelado', N'Atendido', N'NoAsistio'))
        );
    END;

    COMMIT TRANSACTION;
    PRINT 'Esquema de BarberUP preparado correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT DB_NAME() AS BaseDeDatos, s.name AS Esquema, t.name AS Tabla
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE s.name = N'dbo'
  AND t.name IN (N'Servicios', N'Clientes', N'Barberos', N'Usuarios', N'Turnos')
ORDER BY t.name;
