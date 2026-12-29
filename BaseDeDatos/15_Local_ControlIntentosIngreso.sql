-- Límite compartido por Web y API. No cambia cuentas, roles ni contraseñas.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N'BarberiaDB'
    THROW 51000,'Selecciona BarberiaDB local antes de ejecutar este archivo.',1;
IF OBJECT_ID(N'dbo.Usuarios',N'U') IS NULL
    THROW 51001,'Primero prepara la base de usuarios.',1;
IF OBJECT_ID(N'dbo.ControlIntentosIngreso',N'U') IS NULL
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
