-- Catalogo inicial de BarberUP para la base del hosting.
-- Contiene servicios y perfiles publicos de barberos de la app local.
-- No contiene usuarios, contrasenas, clientes ni turnos.
-- Si un nombre ya existe, conserva ese registro sin modificarlo.

USE [db_ad2132_barberup];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'db_ad2132_barberup'
    THROW 51000, 'Selecciona la base db_ad2132_barberup antes de ejecutar este archivo.', 1;

IF OBJECT_ID(N'dbo.Servicios', N'U') IS NULL OR OBJECT_ID(N'dbo.Barberos', N'U') IS NULL
    THROW 51001, 'Ejecuta primero 05_Hosting_Esquema.sql.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    IF NOT EXISTS (SELECT 1 FROM dbo.Servicios WHERE Nombre = N'Corte de pelo')
        INSERT INTO dbo.Servicios (Nombre, Precio, DuracionMinutos, Activo)
        VALUES (N'Corte de pelo', 10000.00, 30, 1);
    IF NOT EXISTS (SELECT 1 FROM dbo.Servicios WHERE Nombre = N'Corte de barba')
        INSERT INTO dbo.Servicios (Nombre, Precio, DuracionMinutos, Activo)
        VALUES (N'Corte de barba', 15000.00, 30, 1);
    IF NOT EXISTS (SELECT 1 FROM dbo.Servicios WHERE Nombre = N'Corte y barba')
        INSERT INTO dbo.Servicios (Nombre, Precio, DuracionMinutos, Activo)
        VALUES (N'Corte y barba', 25000.00, 60, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Barberos WHERE Nombre = N'Martin' AND Apellido = N'Lopez')
        INSERT INTO dbo.Barberos (Nombre, Apellido, Especialidad, Descripcion, FotoUrl, Activo)
        VALUES (N'Martin', N'Lopez', N'Corte', N'Especialista en Corte de cabello', N'', 1);
    IF NOT EXISTS (SELECT 1 FROM dbo.Barberos WHERE Nombre = N'Matias' AND Apellido = N'Lopez')
        INSERT INTO dbo.Barberos (Nombre, Apellido, Especialidad, Descripcion, FotoUrl, Activo)
        VALUES (N'Matias', N'Lopez', N'Corte de barba', N'Corte de Barba', N'~/Imagenes/Barberos/2ca4608429584f6282998b82d594643e.jpg', 1);
    IF NOT EXISTS (SELECT 1 FROM dbo.Barberos WHERE Nombre = N'Brian' AND Apellido = N'Moreno')
        INSERT INTO dbo.Barberos (Nombre, Apellido, Especialidad, Descripcion, FotoUrl, Activo)
        VALUES (N'Brian', N'Moreno', N'Corte de barba', N'corte de barba', N'~/Imagenes/Barberos/655270751de8402897d72033d3bd7dcf.jpg', 0);
    COMMIT TRANSACTION;
    PRINT 'Catalogo de BarberUP cargado correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT Nombre, Precio, DuracionMinutos AS DuracionEstimadaMinutos, Activo
FROM dbo.Servicios ORDER BY Nombre;

SELECT Nombre, Apellido, Especialidad, FotoUrl, Activo
FROM dbo.Barberos ORDER BY Apellido, Nombre;