-- Solo lectura. Ejecutar en la base del hosting antes de actualizar.
SET NOCOUNT ON;
IF DB_NAME() <> N'db_ad2132_barberup'
    THROW 51000,'Selecciona db_ad2132_barberup antes de ejecutar este archivo.',1;

DECLARE @Requeridas TABLE(Tabla SYSNAME,Columna SYSNAME,Tipo SYSNAME);
INSERT @Requeridas VALUES
('Barberos','Id','int'),('Barberos','Nombre','nvarchar'),('Barberos','Apellido','nvarchar'),
('Barberos','Especialidad','nvarchar'),('Barberos','Descripcion','nvarchar'),('Barberos','FotoUrl','nvarchar'),('Barberos','Activo','bit'),
('Clientes','Id','int'),('Clientes','Nombre','nvarchar'),('Clientes','Apellido','nvarchar'),
('Clientes','Telefono','nvarchar'),('Clientes','Email','nvarchar'),('Clientes','Activo','bit'),
('Servicios','Id','int'),('Servicios','Nombre','nvarchar'),('Servicios','Precio','decimal'),
('Servicios','DuracionMinutos','int'),('Servicios','Activo','bit'),
('Turnos','Id','int'),('Turnos','ClienteId','int'),('Turnos','BarberoId','int'),
('Turnos','ServicioId','int'),('Turnos','FechaHora','datetime2'),('Turnos','Estado','nvarchar'),
('Usuarios','Id','int'),('Usuarios','EmailAcceso','nvarchar'),('Usuarios','Perfil','int'),
('Usuarios','ClienteId','int'),('Usuarios','PasswordHash','nvarchar');
IF EXISTS(SELECT 1 FROM @Requeridas r LEFT JOIN sys.columns c
    ON c.object_id=OBJECT_ID(N'dbo.'+r.Tabla) AND c.name=r.Columna
    WHERE c.column_id IS NULL OR TYPE_NAME(c.user_type_id)<>r.Tipo)
    THROW 51001,'La estructura inicial no coincide. No ejecutes la actualizacion; comparti este error.',1;

IF OBJECT_ID(N'dbo.Barberias',N'U') IS NOT NULL
    OR COL_LENGTH(N'dbo.Clientes',N'BarberiaId') IS NOT NULL
    OR COL_LENGTH(N'dbo.Barberos',N'BarberiaId') IS NOT NULL
    OR COL_LENGTH(N'dbo.Servicios',N'BarberiaId') IS NOT NULL
    OR COL_LENGTH(N'dbo.Usuarios',N'BarberiaId') IS NOT NULL
    OR COL_LENGTH(N'dbo.Turnos',N'BarberiaId') IS NOT NULL
    THROW 51002,'La base ya contiene cambios multitenant. Revisar su estado antes de migrar.',1;

IF EXISTS(SELECT 1 FROM dbo.Usuarios u LEFT JOIN dbo.Clientes c ON c.Id=u.ClienteId
    WHERE u.Perfil NOT IN(1,2,3) OR u.Perfil IS NULL
       OR (u.Perfil=1 AND (u.ClienteId IS NULL OR c.Id IS NULL))
       OR (u.Perfil IN(2,3) AND u.ClienteId IS NOT NULL))
    THROW 51003,'Hay cuentas con un perfil o ficha incompatible. No se cambiaron datos.',1;
IF EXISTS(SELECT 1 FROM dbo.Usuarios GROUP BY EmailAcceso HAVING COUNT_BIG(*)>1)
    THROW 51004,'Hay correos de acceso duplicados. Revisar antes de migrar.',1;
IF EXISTS(SELECT 1 FROM dbo.Turnos t
    LEFT JOIN dbo.Clientes c ON c.Id=t.ClienteId
    LEFT JOIN dbo.Barberos b ON b.Id=t.BarberoId
    LEFT JOIN dbo.Servicios s ON s.Id=t.ServicioId
    WHERE c.Id IS NULL OR b.Id IS NULL OR s.Id IS NULL)
    THROW 51005,'Hay turnos con relaciones incompletas. Revisar antes de migrar.',1;
IF NOT EXISTS(SELECT 1 FROM sys.time_zone_info WHERE name=N'Argentina Standard Time')
    THROW 51006,'Falta la zona horaria Argentina Standard Time en SQL Server.',1;

SELECT DB_NAME() AS BaseDeDatos,N'Lista para preparar la actualizacion' AS Resultado,
    (SELECT COUNT_BIG(*) FROM dbo.Clientes) AS Clientes,
    (SELECT COUNT_BIG(*) FROM dbo.Usuarios) AS Usuarios,
    (SELECT COUNT_BIG(*) FROM dbo.Barberos) AS Barberos,
    (SELECT COUNT_BIG(*) FROM dbo.Servicios) AS Servicios,
    (SELECT COUNT_BIG(*) FROM dbo.Turnos) AS Turnos;
