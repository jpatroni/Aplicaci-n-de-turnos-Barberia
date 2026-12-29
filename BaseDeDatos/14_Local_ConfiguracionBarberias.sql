-- Datos públicos y horario propios de cada local. No copia contactos de demostración.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N'BarberiaDB'
    THROW 51000,'Selecciona BarberiaDB local antes de ejecutar este archivo.',1;
IF OBJECT_ID(N'dbo.Barberias',N'U') IS NULL OR OBJECT_ID(N'dbo.Usuarios',N'U') IS NULL
    THROW 51001,'Primero prepara la base multitenant.',1;
IF OBJECT_ID(N'dbo.ConfiguracionBarberias',N'U') IS NULL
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
