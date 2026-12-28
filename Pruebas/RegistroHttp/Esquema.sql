-- Solo para una base nueva de pruebas. @Marca es un parametro del ejecutor.
-- No crea cuentas: las altas se realizan mediante el formulario HTTP real.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'BarberUP_HTTP_Test_' + @Marca
    OR LEN(@Marca) <> 12
    OR @Marca COLLATE Latin1_General_100_BIN2 LIKE N'%[^a-f0-9]%'
    THROW 51000, 'Esta preparacion requiere una base aislada y su marca de prueba.', 1;

CREATE TABLE dbo.Barberias (
    Id INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(100) NOT NULL,
    Activo BIT NOT NULL DEFAULT(1),
    Slug NVARCHAR(80) NULL
);
CREATE TABLE dbo.ConfiguracionBarberias(
        BarberiaId INT NOT NULL PRIMARY KEY REFERENCES dbo.Barberias(Id),
        Telefono VARCHAR(15) NOT NULL DEFAULT(''),
        WhatsApp VARCHAR(15) NOT NULL DEFAULT(''),
        Instagram NVARCHAR(30) NOT NULL DEFAULT(N''),
        Dias INT NOT NULL DEFAULT(124),
        AperturaMinutos INT NOT NULL DEFAULT(540),
        CierreMinutos INT NOT NULL DEFAULT(1260),
        ActualizadaUtc DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_ConfigLocal_Telefono CHECK(Telefono='' OR (LEN(Telefono) BETWEEN 7 AND 15 AND Telefono NOT LIKE '%[^0-9]%' COLLATE Latin1_General_100_BIN2 AND LEFT(Telefono,1)<>'0')),
        CONSTRAINT CK_ConfigLocal_WhatsApp CHECK(WhatsApp='' OR (LEN(WhatsApp) BETWEEN 7 AND 15 AND WhatsApp NOT LIKE '%[^0-9]%' COLLATE Latin1_General_100_BIN2 AND LEFT(WhatsApp,1)<>'0')),
        CONSTRAINT CK_ConfigLocal_Instagram CHECK(Instagram NOT LIKE N'%[^a-zA-Z0-9_.]%' COLLATE Latin1_General_100_BIN2),
        CONSTRAINT CK_ConfigLocal_Horario CHECK(Dias BETWEEN 1 AND 127 AND AperturaMinutos>=0 AND CierreMinutos<=1410 AND AperturaMinutos<CierreMinutos AND AperturaMinutos%30=0 AND CierreMinutos%30=0)
    );

CREATE TABLE dbo.Clientes (
    Id INT IDENTITY PRIMARY KEY,
    BarberiaId INT NULL,
    Nombre NVARCHAR(100) NOT NULL,
    Apellido NVARCHAR(100) NOT NULL,
    Telefono NVARCHAR(30) NOT NULL,
    Email NVARCHAR(254) NOT NULL,
    Activo BIT NOT NULL DEFAULT(1)
);
CREATE TABLE dbo.Usuarios (
    Id INT IDENTITY PRIMARY KEY,
    BarberiaId INT NULL,
    EmailAcceso NVARCHAR(254) NOT NULL UNIQUE,
    Perfil INT NOT NULL,
    VersionCredenciales INT NOT NULL DEFAULT(0),
    ClienteId INT NULL REFERENCES dbo.Clientes(Id),
    PasswordHash NVARCHAR(255) NOT NULL
);
CREATE TABLE dbo.ControlIntentosIngreso(
    Tipo TINYINT NOT NULL, Huella BINARY(32) NOT NULL,
    Intentos INT NOT NULL, VenceUtc DATETIME2(3) NOT NULL,
    CONSTRAINT PK_ControlIntentosIngreso PRIMARY KEY(Tipo,Huella),
    CONSTRAINT CK_ControlIntentosIngreso_Tipo CHECK(Tipo IN (1,2)),
    CONSTRAINT CK_ControlIntentosIngreso_Intentos CHECK(Intentos BETWEEN 1 AND 100)
);
CREATE INDEX IX_ControlIntentosIngreso_Vence ON dbo.ControlIntentosIngreso(VenceUtc);
CREATE TABLE dbo.Barberos (
    Id INT IDENTITY PRIMARY KEY,
    BarberiaId INT NULL REFERENCES dbo.Barberias(Id),
    Nombre NVARCHAR(100) NOT NULL,
    Apellido NVARCHAR(100) NOT NULL,
    Especialidad NVARCHAR(100) NULL,
    Descripcion NVARCHAR(MAX) NULL,
    FotoUrl NVARCHAR(500) NULL,
    Activo BIT NOT NULL DEFAULT(1)
);
CREATE TABLE dbo.Servicios (
    Id INT IDENTITY PRIMARY KEY,
    BarberiaId INT NULL REFERENCES dbo.Barberias(Id),
    Nombre NVARCHAR(100) NOT NULL,
    Precio DECIMAL(10,2) NOT NULL,
    DuracionMinutos INT NOT NULL,
    Activo BIT NOT NULL DEFAULT(1)
);
CREATE TABLE dbo.Turnos (
    Id INT IDENTITY PRIMARY KEY,
    ClienteId INT NOT NULL REFERENCES dbo.Clientes(Id),
    BarberoId INT NOT NULL REFERENCES dbo.Barberos(Id),
    ServicioId INT NOT NULL REFERENCES dbo.Servicios(Id),
    FechaHora DATETIME2 NOT NULL,
    AgendaActualizadaUtc DATETIME2 NULL DEFAULT(SYSUTCDATETIME()),
    Estado NVARCHAR(20) NOT NULL DEFAULT(N'Confirmado')
);

INSERT dbo.Barberias(Nombre, Activo, Slug) VALUES
    (N'HTTP A ' + @Marca, 1, N'http-a-' + @Marca),
    (N'HTTP B ' + @Marca, 1, N'http-b-' + @Marca),
    (N'HTTP Inactiva ' + @Marca, 0, N'http-inactiva-' + @Marca);

INSERT dbo.Servicios(BarberiaId, Nombre, Precio, DuracionMinutos, Activo) VALUES
    (1, N'API A ' + @Marca, 10000, 30, 1),
    (2, N'API B ' + @Marca, 12000, 30, 1),
    (1, N'Oculto ' + @Marca, 10000, 30, 0);
INSERT dbo.Barberos(BarberiaId, Nombre, Apellido, Especialidad, Activo) VALUES
    (1, N'Barbero A ' + @Marca, N'Prueba', N'Corte', 1),
    (2, N'Barbero B ' + @Marca, N'Prueba', N'Corte', 1),
    (1, N'Oculto ' + @Marca, N'Prueba', N'Corte', 0);
