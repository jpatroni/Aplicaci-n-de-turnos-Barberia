-- Generado por GenerarActualizacion.ps1 desde los scripts versionados 07 a 15.
-- Ejecutar completo en SSMS, sin modo SQLCMD, durante mantenimiento de la web.
-- Conserva los datos iniciales en BarberUP. No copia la base local ni crea TotalManager.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 15000;
IF DB_NAME()<>N'db_ad2132_barberup'
    THROW 51000,'Selecciona db_ad2132_barberup antes de ejecutar este archivo.',1;
IF @@TRANCOUNT<>0 THROW 51010,'Ejecutar en una consulta nueva, sin transacciones abiertas.',1;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Bloqueo INT;
    EXEC @Bloqueo=sys.sp_getapplock @Resource=N'BarberUP:MigracionHosting:20261226v1',
        @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @Bloqueo<0 THROW 51011,'Otra actualizacion esta en curso. Espera y revisa su estado.',1;
    DECLARE @Aplicada BIT=0;
    IF OBJECT_ID(N'dbo.BarberUPMigraciones',N'U') IS NOT NULL
        EXEC sys.sp_executesql N'IF EXISTS(SELECT 1 FROM dbo.BarberUPMigraciones WHERE Codigo=N''20261226_multitenant_v1'') SET @Ok=1;',N'@Ok BIT OUTPUT',@Ok=@Aplicada OUTPUT;
    IF @Aplicada=0
    BEGIN
        PRINT N'Verificar estructura inicial';
        EXEC sys.sp_executesql N'-- Solo lectura. Ejecutar en la base del hosting antes de actualizar.
SET NOCOUNT ON;
IF DB_NAME() <> N''db_ad2132_barberup''
    THROW 51000,''Selecciona db_ad2132_barberup antes de ejecutar este archivo.'',1;

DECLARE @Requeridas TABLE(Tabla SYSNAME,Columna SYSNAME,Tipo SYSNAME);
INSERT @Requeridas VALUES
(''Barberos'',''Id'',''int''),(''Barberos'',''Nombre'',''nvarchar''),(''Barberos'',''Apellido'',''nvarchar''),
(''Barberos'',''Especialidad'',''nvarchar''),(''Barberos'',''Descripcion'',''nvarchar''),(''Barberos'',''FotoUrl'',''nvarchar''),(''Barberos'',''Activo'',''bit''),
(''Clientes'',''Id'',''int''),(''Clientes'',''Nombre'',''nvarchar''),(''Clientes'',''Apellido'',''nvarchar''),
(''Clientes'',''Telefono'',''nvarchar''),(''Clientes'',''Email'',''nvarchar''),(''Clientes'',''Activo'',''bit''),
(''Servicios'',''Id'',''int''),(''Servicios'',''Nombre'',''nvarchar''),(''Servicios'',''Precio'',''decimal''),
(''Servicios'',''DuracionMinutos'',''int''),(''Servicios'',''Activo'',''bit''),
(''Turnos'',''Id'',''int''),(''Turnos'',''ClienteId'',''int''),(''Turnos'',''BarberoId'',''int''),
(''Turnos'',''ServicioId'',''int''),(''Turnos'',''FechaHora'',''datetime2''),(''Turnos'',''Estado'',''nvarchar''),
(''Usuarios'',''Id'',''int''),(''Usuarios'',''EmailAcceso'',''nvarchar''),(''Usuarios'',''Perfil'',''int''),
(''Usuarios'',''ClienteId'',''int''),(''Usuarios'',''PasswordHash'',''nvarchar'');
IF EXISTS(SELECT 1 FROM @Requeridas r LEFT JOIN sys.columns c
    ON c.object_id=OBJECT_ID(N''dbo.''+r.Tabla) AND c.name=r.Columna
    WHERE c.column_id IS NULL OR TYPE_NAME(c.user_type_id)<>r.Tipo)
    THROW 51001,''La estructura inicial no coincide. No ejecutes la actualizacion; comparti este error.'',1;

IF OBJECT_ID(N''dbo.Barberias'',N''U'') IS NOT NULL
    OR COL_LENGTH(N''dbo.Clientes'',N''BarberiaId'') IS NOT NULL
    OR COL_LENGTH(N''dbo.Barberos'',N''BarberiaId'') IS NOT NULL
    OR COL_LENGTH(N''dbo.Servicios'',N''BarberiaId'') IS NOT NULL
    OR COL_LENGTH(N''dbo.Usuarios'',N''BarberiaId'') IS NOT NULL
    OR COL_LENGTH(N''dbo.Turnos'',N''BarberiaId'') IS NOT NULL
    THROW 51002,''La base ya contiene cambios multitenant. Revisar su estado antes de migrar.'',1;

IF EXISTS(SELECT 1 FROM dbo.Usuarios u LEFT JOIN dbo.Clientes c ON c.Id=u.ClienteId
    WHERE u.Perfil NOT IN(1,2,3) OR u.Perfil IS NULL
       OR (u.Perfil=1 AND (u.ClienteId IS NULL OR c.Id IS NULL))
       OR (u.Perfil IN(2,3) AND u.ClienteId IS NOT NULL))
    THROW 51003,''Hay cuentas con un perfil o ficha incompatible. No se cambiaron datos.'',1;
IF EXISTS(SELECT 1 FROM dbo.Usuarios GROUP BY EmailAcceso HAVING COUNT_BIG(*)>1)
    THROW 51004,''Hay correos de acceso duplicados. Revisar antes de migrar.'',1;
IF EXISTS(SELECT 1 FROM dbo.Turnos t
    LEFT JOIN dbo.Clientes c ON c.Id=t.ClienteId
    LEFT JOIN dbo.Barberos b ON b.Id=t.BarberoId
    LEFT JOIN dbo.Servicios s ON s.Id=t.ServicioId
    WHERE c.Id IS NULL OR b.Id IS NULL OR s.Id IS NULL)
    THROW 51005,''Hay turnos con relaciones incompletas. Revisar antes de migrar.'',1;
IF NOT EXISTS(SELECT 1 FROM sys.time_zone_info WHERE name=N''Argentina Standard Time'')
    THROW 51006,''Falta la zona horaria Argentina Standard Time en SQL Server.'',1;

SELECT DB_NAME() AS BaseDeDatos,N''Lista para preparar la actualizacion'' AS Resultado,
    (SELECT COUNT_BIG(*) FROM dbo.Clientes) AS Clientes,
    (SELECT COUNT_BIG(*) FROM dbo.Usuarios) AS Usuarios,
    (SELECT COUNT_BIG(*) FROM dbo.Barberos) AS Barberos,
    (SELECT COUNT_BIG(*) FROM dbo.Servicios) AS Servicios,
    (SELECT COUNT_BIG(*) FROM dbo.Turnos) AS Turnos;
';
        PRINT N'Preparar la barberia inicial y asignar los datos existentes';
        EXEC sys.sp_executesql N'-- Fragmento usado exclusivamente por GenerarActualizacion.ps1.
-- Los datos iniciales confirmados como pruebas pertenecen al local BarberUP.
IF @@TRANCOUNT=0 THROW 51020,''Este fragmento requiere la transaccion de actualizacion.'',1;

DECLARE @N BIGINT;
SELECT @N=COUNT_BIG(*) FROM dbo.Barberos WITH(TABLOCKX,HOLDLOCK);
SELECT @N=COUNT_BIG(*) FROM dbo.Clientes WITH(TABLOCKX,HOLDLOCK);
SELECT @N=COUNT_BIG(*) FROM dbo.Servicios WITH(TABLOCKX,HOLDLOCK);
SELECT @N=COUNT_BIG(*) FROM dbo.Turnos WITH(TABLOCKX,HOLDLOCK);
SELECT @N=COUNT_BIG(*) FROM dbo.Usuarios WITH(TABLOCKX,HOLDLOCK);

CREATE TABLE dbo.Barberias(
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Barberias PRIMARY KEY,
    Nombre NVARCHAR(100) NOT NULL,
    Activo BIT NOT NULL CONSTRAINT DF_Barberias_Activo DEFAULT(1)
);
INSERT dbo.Barberias(Nombre,Activo) VALUES(N''BarberUP'',1);
DECLARE @Inicial INT=CONVERT(INT,SCOPE_IDENTITY());

ALTER TABLE dbo.Clientes ADD BarberiaId INT NULL;
ALTER TABLE dbo.Barberos ADD BarberiaId INT NULL;
ALTER TABLE dbo.Servicios ADD BarberiaId INT NULL;
ALTER TABLE dbo.Usuarios ADD BarberiaId INT NULL;
-- Compilar despues de agregar las columnas evita el error 207.
EXEC sys.sp_executesql N''
    UPDATE dbo.Clientes SET BarberiaId=@Id;
    UPDATE dbo.Barberos SET BarberiaId=@Id;
    UPDATE dbo.Servicios SET BarberiaId=@Id;
    UPDATE dbo.Usuarios SET BarberiaId=@Id;
    ALTER TABLE dbo.Clientes ALTER COLUMN BarberiaId INT NOT NULL;
    ALTER TABLE dbo.Barberos ALTER COLUMN BarberiaId INT NOT NULL;
    ALTER TABLE dbo.Servicios ALTER COLUMN BarberiaId INT NOT NULL;
    ALTER TABLE dbo.Barberos WITH CHECK ADD CONSTRAINT FK_Barberos_Barberias
        FOREIGN KEY(BarberiaId) REFERENCES dbo.Barberias(Id);
    ALTER TABLE dbo.Servicios WITH CHECK ADD CONSTRAINT FK_Servicios_Barberias
        FOREIGN KEY(BarberiaId) REFERENCES dbo.Barberias(Id);
    IF NOT EXISTS(SELECT 1 FROM sys.indexes i
        JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal=1
        JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
        WHERE i.object_id=OBJECT_ID(N''''dbo.Usuarios'''') AND i.is_unique=1 AND i.is_disabled=0
            AND i.has_filter=0 AND c.name=N''''EmailAcceso''''
            AND NOT EXISTS(SELECT 1 FROM sys.index_columns extra
                WHERE extra.object_id=i.object_id AND extra.index_id=i.index_id AND extra.key_ordinal>1))
        CREATE UNIQUE INDEX UX_Usuarios_EmailAcceso_Hosting ON dbo.Usuarios(EmailAcceso);
'',N''@Id INT'',@Id=@Inicial;
-- Ninguna columna recibe un DEFAULT de barberia: cada alta debe indicar su propietario.
';
        PRINT N'07_Local_TurnosPorBarberia.sql';
        EXEC sys.sp_executesql N'-- Ejecutar en BarberiaDB LOCAL, despues de asignar BarberiaId
-- a Clientes, Barberos y Servicios. Adaptado para hosting por el generador.
-- Conserva los turnos existentes e infiere su barberia por sus relaciones.
-- Si encuentra datos de distintas barberias, deshace toda la migracion.
-- Se puede ejecutar nuevamente sin duplicar columnas ni restricciones.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N''db_ad2132_barberup''
    THROW 51000, ''Selecciona la base local BarberiaDB antes de ejecutar este archivo.'', 1;

IF OBJECT_ID(N''dbo.Barberias'', N''U'') IS NULL
    OR OBJECT_ID(N''dbo.Turnos'', N''U'') IS NULL
    OR COL_LENGTH(N''dbo.Clientes'', N''BarberiaId'') IS NULL
    OR COL_LENGTH(N''dbo.Barberos'', N''BarberiaId'') IS NULL
    OR COL_LENGTH(N''dbo.Servicios'', N''BarberiaId'') IS NULL
    THROW 51001, ''Primero prepara las barberias de clientes, barberos y servicios.'', 1;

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
        THROW 51002, ''Hay turnos sin barberia o con relaciones de distintas barberias. Revisa esos datos primero.'', 1;

    IF COL_LENGTH(N''dbo.Turnos'', N''BarberiaId'') IS NULL
        ALTER TABLE dbo.Turnos ADD BarberiaId INT NULL;

    -- Este lote se compila despues de crear la columna, para evitar el error 207.
    EXEC sys.sp_executesql N''
        IF EXISTS (
            SELECT 1
            FROM dbo.Turnos t
            INNER JOIN dbo.Clientes c ON c.Id = t.ClienteId
            WHERE t.BarberiaId IS NOT NULL AND t.BarberiaId <> c.BarberiaId
        )
            THROW 51003, ''''Hay turnos con una barberia distinta de sus participantes.'''', 1;

        UPDATE t
        SET BarberiaId = c.BarberiaId
        FROM dbo.Turnos t
        INNER JOIN dbo.Clientes c ON c.Id = t.ClienteId
        WHERE t.BarberiaId IS NULL;

        IF EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N''''dbo.Turnos'''')
              AND name = N''''BarberiaId'''' AND is_nullable = 1
        )
            ALTER TABLE dbo.Turnos ALTER COLUMN BarberiaId INT NOT NULL;

        -- SQL necesita claves unicas para validar tambien la barberia de cada relacion.
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''''dbo.Clientes'''') AND name = N''''UX_Clientes_Barberia_Id'''')
            CREATE UNIQUE INDEX UX_Clientes_Barberia_Id ON dbo.Clientes(BarberiaId, Id);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''''dbo.Barberos'''') AND name = N''''UX_Barberos_Barberia_Id'''')
            CREATE UNIQUE INDEX UX_Barberos_Barberia_Id ON dbo.Barberos(BarberiaId, Id);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''''dbo.Servicios'''') AND name = N''''UX_Servicios_Barberia_Id'''')
            CREATE UNIQUE INDEX UX_Servicios_Barberia_Id ON dbo.Servicios(BarberiaId, Id);

        IF OBJECT_ID(N''''dbo.FK_Turnos_Barberias'''', N''''F'''') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_Barberias
                FOREIGN KEY (BarberiaId) REFERENCES dbo.Barberias(Id);
        IF OBJECT_ID(N''''dbo.FK_Turnos_ClienteBarberia'''', N''''F'''') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_ClienteBarberia
                FOREIGN KEY (BarberiaId, ClienteId) REFERENCES dbo.Clientes(BarberiaId, Id);
        IF OBJECT_ID(N''''dbo.FK_Turnos_BarberoBarberia'''', N''''F'''') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_BarberoBarberia
                FOREIGN KEY (BarberiaId, BarberoId) REFERENCES dbo.Barberos(BarberiaId, Id);
        IF OBJECT_ID(N''''dbo.FK_Turnos_ServicioBarberia'''', N''''F'''') IS NULL
            ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_ServicioBarberia
                FOREIGN KEY (BarberiaId, ServicioId) REFERENCES dbo.Servicios(BarberiaId, Id);

        ALTER TABLE dbo.Turnos WITH CHECK CHECK CONSTRAINT
            FK_Turnos_Barberias, FK_Turnos_ClienteBarberia,
            FK_Turnos_BarberoBarberia, FK_Turnos_ServicioBarberia;
    '';

    COMMIT TRANSACTION;
    PRINT ''Turnos vinculados a su barberia y relaciones verificadas correctamente.'';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
';
        PRINT N'08_Local_CuentasYClientesPorBarberia.sql';
        EXEC sys.sp_executesql N'-- Ejecutar en BarberiaDB LOCAL. Adaptado para hosting por el generador.
-- Requiere la asignacion previa de barberias y el esquema del archivo 07.
-- Conserva las fichas y cuentas existentes. No asigna una barberia por defecto.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N''db_ad2132_barberup''
    THROW 51000, ''Selecciona la base local BarberiaDB antes de ejecutar este archivo.'', 1;

IF COL_LENGTH(N''dbo.Usuarios'', N''BarberiaId'') IS NULL
    OR COL_LENGTH(N''dbo.Clientes'', N''BarberiaId'') IS NULL
    THROW 51001, ''Primero prepara las barberias de cuentas y clientes.'', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (
        SELECT 1 FROM dbo.Clientes c WITH (UPDLOCK, HOLDLOCK)
        LEFT JOIN dbo.Barberias b WITH (HOLDLOCK) ON b.Id = c.BarberiaId
        WHERE c.BarberiaId IS NULL OR b.Id IS NULL
    )
        THROW 51002, ''Hay fichas sin una barberia valida. Revisa esos datos primero.'', 1;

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
        THROW 51003, ''Hay cuentas con perfil, barberia o ficha incompatibles. Revisa esos datos primero.'', 1;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''dbo.Clientes'') AND name = N''UX_Clientes_Barberia_Id'')
        CREATE UNIQUE INDEX UX_Clientes_Barberia_Id ON dbo.Clientes(BarberiaId, Id);

    -- No admite cuentas sin barberia, salvo TotalManager, que es global.
    IF OBJECT_ID(N''dbo.CK_Usuarios_Perfil'', N''C'') IS NOT NULL
        ALTER TABLE dbo.Usuarios DROP CONSTRAINT CK_Usuarios_Perfil;
    ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT CK_Usuarios_Perfil
        CHECK (Perfil IN (1, 2, 3, 4));

    IF OBJECT_ID(N''dbo.CK_Usuarios_PerfilCliente'', N''C'') IS NOT NULL
        ALTER TABLE dbo.Usuarios DROP CONSTRAINT CK_Usuarios_PerfilCliente;
    ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT CK_Usuarios_PerfilCliente
        CHECK ((Perfil = 1 AND ClienteId IS NOT NULL)
            OR (Perfil IN (2, 3, 4) AND ClienteId IS NULL));

    IF OBJECT_ID(N''dbo.CK_Usuarios_PerfilBarberia'', N''C'') IS NOT NULL
        ALTER TABLE dbo.Usuarios DROP CONSTRAINT CK_Usuarios_PerfilBarberia;
    ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT CK_Usuarios_PerfilBarberia
        CHECK ((Perfil IN (1, 2, 3) AND BarberiaId IS NOT NULL)
            OR (Perfil = 4 AND BarberiaId IS NULL));

    -- CHECK evita el NULL; esta relacion comprueba que la barberia exista.
    IF OBJECT_ID(N''dbo.FK_Clientes_Barberias'', N''F'') IS NULL
        ALTER TABLE dbo.Clientes WITH CHECK ADD CONSTRAINT FK_Clientes_Barberias
            FOREIGN KEY (BarberiaId) REFERENCES dbo.Barberias(Id);
    IF OBJECT_ID(N''dbo.FK_Usuarios_Barberias'', N''F'') IS NULL
        ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT FK_Usuarios_Barberias
            FOREIGN KEY (BarberiaId) REFERENCES dbo.Barberias(Id);
    IF OBJECT_ID(N''dbo.CK_Clientes_BarberiaObligatoria'', N''C'') IS NULL
        ALTER TABLE dbo.Clientes WITH CHECK ADD CONSTRAINT CK_Clientes_BarberiaObligatoria
            CHECK (BarberiaId IS NOT NULL);

    -- SQL rechaza una cuenta enlazada con una ficha de otro local.
    IF OBJECT_ID(N''dbo.FK_Usuarios_ClienteBarberia'', N''F'') IS NULL
        ALTER TABLE dbo.Usuarios WITH CHECK ADD CONSTRAINT FK_Usuarios_ClienteBarberia
            FOREIGN KEY (BarberiaId, ClienteId) REFERENCES dbo.Clientes(BarberiaId, Id);

    ALTER TABLE dbo.Clientes WITH CHECK CHECK CONSTRAINT
        FK_Clientes_Barberias, CK_Clientes_BarberiaObligatoria;
    ALTER TABLE dbo.Usuarios WITH CHECK CHECK CONSTRAINT
        FK_Usuarios_Barberias, FK_Usuarios_ClienteBarberia,
        CK_Usuarios_Perfil, CK_Usuarios_PerfilCliente, CK_Usuarios_PerfilBarberia;

    COMMIT TRANSACTION;
    PRINT ''Cuentas y fichas verificadas por barberia.'';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
';
        PRINT N'09_Local_EnlacesDeRegistro.sql';
        EXEC sys.sp_executesql N'-- Ejecutar en BarberiaDB LOCAL. Adaptado para hosting por el generador.
-- Slug es el nombre publico del local en /b/{slug}/registro.
-- No habilita consultas de datos privados ni modifica fichas o cuentas.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N''db_ad2132_barberup''
    THROW 51000, ''Selecciona la base local BarberiaDB antes de ejecutar este archivo.'', 1;
IF OBJECT_ID(N''dbo.Barberias'', N''U'') IS NULL
    THROW 51001, ''Primero prepara la tabla de barberias.'', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N''dbo.Barberias'', N''Slug'') IS NULL
        ALTER TABLE dbo.Barberias ADD Slug NVARCHAR(80) NULL;

    EXEC sys.sp_executesql N''
        -- Conserva los enlaces existentes. BarberUP recibe su nombre de marca
        -- solo si identifica un unico local y ese enlace aun no esta ocupado.
        IF (SELECT COUNT(*) FROM dbo.Barberias WHERE Nombre = N''''BarberUP'''' AND Slug IS NULL) = 1
            AND NOT EXISTS (SELECT 1 FROM dbo.Barberias WHERE Slug = N''''barberup'''')
            UPDATE dbo.Barberias SET Slug = N''''barberup'''' WHERE Nombre = N''''BarberUP'''' AND Slug IS NULL;

        UPDATE dbo.Barberias
        SET Slug = N''''barberia-'''' + CONVERT(NVARCHAR(11), Id)
        WHERE Slug IS NULL;

        IF OBJECT_ID(N''''dbo.CK_Barberias_Slug'''', N''''C'''') IS NULL
            ALTER TABLE dbo.Barberias WITH CHECK ADD CONSTRAINT CK_Barberias_Slug CHECK (
                Slug IS NULL OR (
                    DATALENGTH(Slug) > 0
                    AND Slug COLLATE Latin1_General_100_BIN2 NOT LIKE N''''%[^a-z0-9-]%''''
                    AND LEFT(Slug, 1) <> N''''-'''' AND RIGHT(Slug, 1) <> N''''-''''
                    AND CHARINDEX(N''''--'''', Slug) = 0
                )
            );
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''''dbo.Barberias'''') AND name = N''''UX_Barberias_Slug'''')
            CREATE UNIQUE INDEX UX_Barberias_Slug ON dbo.Barberias(Slug) WHERE Slug IS NOT NULL;

        ALTER TABLE dbo.Barberias WITH CHECK CHECK CONSTRAINT CK_Barberias_Slug;
    '';

    COMMIT TRANSACTION;
    PRINT ''Enlaces de registro preparados por barberia.'';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
';
        PRINT N'10_Local_RecuperacionContrasenas.sql';
        EXEC sys.sp_executesql N'-- Esquema local de recuperación y cola de correos. Adaptado para hosting por el generador.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N''db_ad2132_barberup''
    THROW 51000,''Selecciona BarberiaDB local antes de ejecutar este archivo.'',1;
IF COL_LENGTH(N''dbo.Usuarios'',N''BarberiaId'') IS NULL
    THROW 51001,''Primero prepara el esquema multitenant.'',1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF COL_LENGTH(N''dbo.Usuarios'',N''VersionCredenciales'') IS NULL
        ALTER TABLE dbo.Usuarios ADD VersionCredenciales INT NOT NULL
            CONSTRAINT DF_Usuarios_VersionCredenciales DEFAULT(0) WITH VALUES;
    IF OBJECT_ID(N''dbo.RecuperacionesContrasena'',N''U'') IS NULL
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
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.RecuperacionesContrasena'') AND name=N''IX_Recuperaciones_UsuarioFecha'')
        CREATE INDEX IX_Recuperaciones_UsuarioFecha ON dbo.RecuperacionesContrasena(UsuarioId,CreadaUtc);
    IF OBJECT_ID(N''dbo.IntentosRecuperacion'',N''U'') IS NULL
        CREATE TABLE dbo.IntentosRecuperacion(
            Id BIGINT IDENTITY PRIMARY KEY, OrigenHash BINARY(32) NOT NULL, CreadaUtc DATETIME2 NOT NULL
        );
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.IntentosRecuperacion'') AND name=N''IX_IntentosRecuperacion_OrigenFecha'')
        CREATE INDEX IX_IntentosRecuperacion_OrigenFecha ON dbo.IntentosRecuperacion(OrigenHash,CreadaUtc);
    IF OBJECT_ID(N''dbo.CorreosRecuperacion'',N''U'') IS NULL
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
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.CorreosRecuperacion'') AND name=N''IX_CorreosRecuperacion_Pendientes'')
        CREATE INDEX IX_CorreosRecuperacion_Pendientes ON dbo.CorreosRecuperacion(Estado,ProximoIntentoUtc,LeaseHastaUtc);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
';
        PRINT N'11_Local_RecordatoriosTurnos.sql';
        EXEC sys.sp_executesql N'-- Solo BarberiaDB local. No envía mensajes ni cambia reservas existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N''db_ad2132_barberup''
    THROW 51000,''Selecciona BarberiaDB local antes de ejecutar este archivo.'',1;
IF COL_LENGTH(N''dbo.Turnos'',N''BarberiaId'') IS NULL
    THROW 51001,''Primero prepara las relaciones multitenant de turnos.'',1;
IF NOT EXISTS(SELECT 1 FROM sys.time_zone_info WHERE name=N''Argentina Standard Time'')
    THROW 51002,''SQL Server necesita la zona horaria Argentina Standard Time.'',1;
BEGIN TRY
    BEGIN TRANSACTION;
    -- Las reservas antiguas quedan NULL: no se inventa una fecha de creación.
    IF COL_LENGTH(N''dbo.Turnos'',N''AgendaActualizadaUtc'') IS NULL
        ALTER TABLE dbo.Turnos ADD AgendaActualizadaUtc DATETIME2 NULL
            CONSTRAINT DF_Turnos_AgendaActualizadaUtc DEFAULT(SYSUTCDATETIME());
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.Turnos'') AND name=N''UX_Turnos_Barberia_Id'')
        CREATE UNIQUE INDEX UX_Turnos_Barberia_Id ON dbo.Turnos(BarberiaId,Id);
    IF OBJECT_ID(N''dbo.RecordatoriosTurnos'',N''U'') IS NULL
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
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.RecordatoriosTurnos'') AND name=N''IX_Recordatorios_Pendientes'')
        CREATE INDEX IX_Recordatorios_Pendientes ON dbo.RecordatoriosTurnos(Estado,ProximoIntentoUtc,LeaseHastaUtc);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
';
        PRINT N'12_Local_PreferenciasWhatsApp.sql';
        EXEC sys.sp_executesql N'-- Solo BarberiaDB local. No activa WhatsApp ni autoriza a clientes existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N''db_ad2132_barberup''
    THROW 51000,''Selecciona BarberiaDB local antes de ejecutar este archivo.'',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.Clientes'') AND name=N''UX_Clientes_Barberia_Id'')
    THROW 51001,''Primero aplica las relaciones multitenant de cuentas y clientes (script 08).'',1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.Usuarios'') AND name=N''UX_Usuarios_Barberia_Id'')
        CREATE UNIQUE INDEX UX_Usuarios_Barberia_Id ON dbo.Usuarios(BarberiaId,Id);
    IF OBJECT_ID(N''dbo.PreferenciasWhatsAppClientes'',N''U'') IS NULL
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
                    AND LEN(Telefono) BETWEEN 7 AND 15 AND LEFT(Telefono,1)<>''0''
                    AND Telefono COLLATE Latin1_General_100_BIN2 NOT LIKE ''%[^0-9]%'')
                OR (PermiteRecordatorios=0 AND Telefono='''' AND RetiradoUtc IS NOT NULL))
        );
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
';
        PRINT N'13_Local_RecordatoriosWhatsApp.sql';
        EXEC sys.sp_executesql N'-- Solo BarberiaDB local. Prepara una cola independiente: no programa ni envía mensajes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N''db_ad2132_barberup''
    THROW 51000,''Selecciona BarberiaDB local antes de ejecutar este archivo.'',1;
IF OBJECT_ID(N''dbo.PreferenciasWhatsAppClientes'',N''U'') IS NULL
    OR COL_LENGTH(N''dbo.Turnos'',N''AgendaActualizadaUtc'') IS NULL
    THROW 51001,''Primero aplica los scripts locales 11 y 12.'',1;
IF NOT EXISTS(SELECT 1 FROM sys.time_zone_info WHERE name=N''Argentina Standard Time'')
    THROW 51002,''SQL Server necesita la zona horaria Argentina Standard Time.'',1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N''dbo.RecordatoriosWhatsApp'',N''U'') IS NULL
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
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.RecordatoriosWhatsApp'') AND name=N''IX_RecordatorioWA_Pendientes'')
        CREATE INDEX IX_RecordatorioWA_Pendientes ON dbo.RecordatoriosWhatsApp(BarberiaId,Estado,ProgramadoUtc,LeaseHastaUtc);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
';
        PRINT N'14_Local_ConfiguracionBarberias.sql';
        EXEC sys.sp_executesql N'-- Datos públicos y horario propios de cada local. No copia contactos de demostración.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N''db_ad2132_barberup''
    THROW 51000,''Selecciona BarberiaDB local antes de ejecutar este archivo.'',1;
IF OBJECT_ID(N''dbo.Barberias'',N''U'') IS NULL OR OBJECT_ID(N''dbo.Usuarios'',N''U'') IS NULL
    THROW 51001,''Primero prepara la base multitenant.'',1;
IF OBJECT_ID(N''dbo.ConfiguracionBarberias'',N''U'') IS NULL
    CREATE TABLE dbo.ConfiguracionBarberias(
        BarberiaId INT NOT NULL PRIMARY KEY REFERENCES dbo.Barberias(Id),
        Telefono VARCHAR(15) NOT NULL DEFAULT(''''),
        WhatsApp VARCHAR(15) NOT NULL DEFAULT(''''),
        Instagram NVARCHAR(30) NOT NULL DEFAULT(N''''),
        Dias INT NOT NULL DEFAULT(124),
        AperturaMinutos INT NOT NULL DEFAULT(540),
        CierreMinutos INT NOT NULL DEFAULT(1260),
        ActualizadaUtc DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_ConfigLocal_Telefono CHECK(Telefono='''' OR (LEN(Telefono) BETWEEN 7 AND 15 AND Telefono NOT LIKE ''%[^0-9]%'' COLLATE Latin1_General_100_BIN2 AND LEFT(Telefono,1)<>''0'')),
        CONSTRAINT CK_ConfigLocal_WhatsApp CHECK(WhatsApp='''' OR (LEN(WhatsApp) BETWEEN 7 AND 15 AND WhatsApp NOT LIKE ''%[^0-9]%'' COLLATE Latin1_General_100_BIN2 AND LEFT(WhatsApp,1)<>''0'')),
        CONSTRAINT CK_ConfigLocal_Instagram CHECK(Instagram NOT LIKE N''%[^a-zA-Z0-9_.]%'' COLLATE Latin1_General_100_BIN2),
        CONSTRAINT CK_ConfigLocal_Horario CHECK(Dias BETWEEN 1 AND 127 AND AperturaMinutos>=0 AND CierreMinutos<=1410 AND AperturaMinutos<CierreMinutos AND AperturaMinutos%30=0 AND CierreMinutos%30=0)
    );
';
        PRINT N'15_Local_ControlIntentosIngreso.sql';
        EXEC sys.sp_executesql N'-- Límite compartido por Web y API. No cambia cuentas, roles ni contraseñas.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N''db_ad2132_barberup''
    THROW 51000,''Selecciona BarberiaDB local antes de ejecutar este archivo.'',1;
IF OBJECT_ID(N''dbo.Usuarios'',N''U'') IS NULL
    THROW 51001,''Primero prepara la base de usuarios.'',1;
IF OBJECT_ID(N''dbo.ControlIntentosIngreso'',N''U'') IS NULL
BEGIN
    CREATE TABLE dbo.ControlIntentosIngreso(
        Tipo TINYINT NOT NULL,
        Huella BINARY(32) NOT NULL,
        Intentos INT NOT NULL,
        VenceUtc DATETIME2(3) NOT NULL,
        CONSTRAINT PK_ControlIntentosIngreso PRIMARY KEY(Tipo,Huella),
        CONSTRAINT CK_ControlIntentosIngreso_Tipo CHECK(Tipo IN (1,2)),
        CONSTRAINT CK_ControlIntentosIngreso_Intentos CHECK(Intentos BETWEEN 1 AND 100)
    );
    CREATE INDEX IX_ControlIntentosIngreso_Vence ON dbo.ControlIntentosIngreso(VenceUtc);
END;
';
        EXEC sys.sp_executesql N'
            IF OBJECT_ID(N''dbo.BarberUPMigraciones'',N''U'') IS NULL
                CREATE TABLE dbo.BarberUPMigraciones(
                    Codigo VARCHAR(80) NOT NULL PRIMARY KEY,
                    BarberiaInicialId INT NOT NULL REFERENCES dbo.Barberias(Id),
                    AplicadaUtc DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME())
                );
            INSERT dbo.BarberUPMigraciones(Codigo,BarberiaInicialId)
                SELECT ''20261226_multitenant_v1'',Id FROM dbo.Barberias WHERE Slug=N''barberup'';
            IF @@ROWCOUNT<>1 THROW 51012,''No se pudo registrar la barberia inicial.'',1;
        ';
    END;
        PRINT N'Verificar el resultado';
        EXEC sys.sp_executesql N'-- Solo lectura; no crea cuentas ni activa procesadores.
SET NOCOUNT ON;
IF DB_NAME()<>N''db_ad2132_barberup''
    THROW 51000,''Selecciona db_ad2132_barberup antes de ejecutar este archivo.'',1;
IF EXISTS(SELECT 1 FROM(VALUES(N''Barberias''),(N''ConfiguracionBarberias''),(N''ControlIntentosIngreso''),
    (N''RecuperacionesContrasena''),(N''IntentosRecuperacion''),(N''CorreosRecuperacion''),
    (N''RecordatoriosTurnos''),(N''PreferenciasWhatsAppClientes''),(N''RecordatoriosWhatsApp'')) AS r(Tabla)
    WHERE OBJECT_ID(N''dbo.''+r.Tabla,N''U'') IS NULL)
    THROW 51030,''Faltan tablas de la actualizacion. No publiques aun.'',1;
IF COL_LENGTH(N''dbo.Usuarios'',N''VersionCredenciales'') IS NULL
    OR COL_LENGTH(N''dbo.Turnos'',N''AgendaActualizadaUtc'') IS NULL
    OR COL_LENGTH(N''dbo.Barberias'',N''Slug'') IS NULL
    THROW 51031,''Faltan columnas de la actualizacion. No publiques aun.'',1;

EXEC sys.sp_executesql N''
    IF EXISTS(SELECT 1 FROM dbo.Clientes c LEFT JOIN dbo.Barberias b ON b.Id=c.BarberiaId WHERE b.Id IS NULL)
       OR EXISTS(SELECT 1 FROM dbo.Barberos c LEFT JOIN dbo.Barberias b ON b.Id=c.BarberiaId WHERE b.Id IS NULL)
       OR EXISTS(SELECT 1 FROM dbo.Servicios c LEFT JOIN dbo.Barberias b ON b.Id=c.BarberiaId WHERE b.Id IS NULL)
        THROW 51032,''''Hay registros sin una barberia valida.'''',1;
    IF EXISTS(SELECT 1 FROM dbo.Usuarios u LEFT JOIN dbo.Barberias b ON b.Id=u.BarberiaId
        LEFT JOIN dbo.Clientes c ON c.Id=u.ClienteId AND c.BarberiaId=u.BarberiaId
        WHERE u.Perfil NOT IN(1,2,3,4)
           OR (u.Perfil IN(1,2,3) AND b.Id IS NULL)
           OR (u.Perfil=4 AND (u.BarberiaId IS NOT NULL OR u.ClienteId IS NOT NULL))
           OR (u.Perfil=1 AND c.Id IS NULL)
           OR (u.Perfil IN(2,3) AND u.ClienteId IS NOT NULL))
        THROW 51033,''''Hay cuentas con relaciones incompatibles.'''',1;
    IF EXISTS(SELECT 1 FROM dbo.Turnos t
        LEFT JOIN dbo.Clientes c ON c.Id=t.ClienteId AND c.BarberiaId=t.BarberiaId
        LEFT JOIN dbo.Barberos b ON b.Id=t.BarberoId AND b.BarberiaId=t.BarberiaId
        LEFT JOIN dbo.Servicios s ON s.Id=t.ServicioId AND s.BarberiaId=t.BarberiaId
        WHERE c.Id IS NULL OR b.Id IS NULL OR s.Id IS NULL)
        THROW 51034,''''Hay turnos con participantes de otro local.'''',1;
'';

DECLARE @Relaciones TABLE(Nombre SYSNAME);
INSERT @Relaciones VALUES
    (N''FK_Clientes_Barberias''),(N''FK_Barberos_Barberias''),(N''FK_Servicios_Barberias''),
    (N''FK_Usuarios_Barberias''),(N''FK_Usuarios_ClienteBarberia''),
    (N''FK_Turnos_Barberias''),(N''FK_Turnos_ClienteBarberia''),(N''FK_Turnos_BarberoBarberia''),(N''FK_Turnos_ServicioBarberia''),
    (N''FK_Recordatorio_Turno''),(N''FK_Recordatorio_Cliente''),(N''FK_Recordatorio_Barbero''),(N''FK_Recordatorio_Servicio''),
    (N''FK_PreferenciasWhatsApp_Cliente''),(N''FK_PreferenciasWhatsApp_Usuario''),
    (N''FK_RecordatorioWA_Turno''),(N''FK_RecordatorioWA_Cliente''),(N''FK_RecordatorioWA_Barbero''),(N''FK_RecordatorioWA_Servicio'');
IF EXISTS(SELECT 1 FROM @Relaciones r LEFT JOIN sys.foreign_keys f
    ON f.object_id=OBJECT_ID(N''dbo.''+r.Nombre,N''F'') WHERE f.object_id IS NULL)
    THROW 51035,''Faltan relaciones de aislamiento. No publiques aun.'',1;
IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id IN(
    OBJECT_ID(N''dbo.Clientes''),OBJECT_ID(N''dbo.Barberos''),OBJECT_ID(N''dbo.Servicios''),
    OBJECT_ID(N''dbo.Usuarios''),OBJECT_ID(N''dbo.Turnos''),OBJECT_ID(N''dbo.PreferenciasWhatsAppClientes''),
    OBJECT_ID(N''dbo.RecordatoriosTurnos''),OBJECT_ID(N''dbo.RecordatoriosWhatsApp''))
    AND (is_disabled=1 OR is_not_trusted=1))
    THROW 51035,''Hay relaciones deshabilitadas o sin verificar. No publiques aun.'',1;
IF EXISTS(SELECT 1 FROM (VALUES(N''CK_Usuarios_Perfil''),(N''CK_Usuarios_PerfilCliente''),(N''CK_Usuarios_PerfilBarberia'')) r(Nombre)
    WHERE OBJECT_ID(N''dbo.''+r.Nombre,N''C'') IS NULL)
    THROW 51036,''Faltan restricciones de perfiles.'',1;
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id IN(
    OBJECT_ID(N''dbo.Usuarios''),OBJECT_ID(N''dbo.Clientes''),OBJECT_ID(N''dbo.Barberias''))
    AND (is_disabled=1 OR is_not_trusted=1))
    THROW 51036,''Hay restricciones deshabilitadas o sin verificar.'',1;

EXEC sys.sp_executesql N''
    SELECT DB_NAME() AS BaseDeDatos,N''''Estructura preparada'''' AS Resultado,
        (SELECT COUNT_BIG(*) FROM dbo.Barberias) AS Barberias,
        (SELECT COUNT_BIG(*) FROM dbo.Clientes) AS Clientes,
        (SELECT COUNT_BIG(*) FROM dbo.Usuarios) AS Usuarios,
        (SELECT COUNT_BIG(*) FROM dbo.Barberos) AS Barberos,
        (SELECT COUNT_BIG(*) FROM dbo.Servicios) AS Servicios,
        (SELECT COUNT_BIG(*) FROM dbo.Turnos) AS Turnos;
'';
';
    COMMIT;
    SET LOCK_TIMEOUT -1;
    PRINT N'Actualizacion completa. Las cuentas conservan sus perfiles y contrasenas. TotalManager se configura por separado.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    SET LOCK_TIMEOUT -1;
    THROW;
END CATCH;
