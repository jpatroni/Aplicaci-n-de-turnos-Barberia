-- Fragmento usado exclusivamente por GenerarActualizacion.ps1.
-- Los datos iniciales confirmados como pruebas pertenecen al local BarberUP.
IF @@TRANCOUNT=0 THROW 51020,'Este fragmento requiere la transaccion de actualizacion.',1;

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
INSERT dbo.Barberias(Nombre,Activo) VALUES(N'BarberUP',1);
DECLARE @Inicial INT=CONVERT(INT,SCOPE_IDENTITY());

ALTER TABLE dbo.Clientes ADD BarberiaId INT NULL;
ALTER TABLE dbo.Barberos ADD BarberiaId INT NULL;
ALTER TABLE dbo.Servicios ADD BarberiaId INT NULL;
ALTER TABLE dbo.Usuarios ADD BarberiaId INT NULL;
-- Compilar despues de agregar las columnas evita el error 207.
EXEC sys.sp_executesql N'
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
        WHERE i.object_id=OBJECT_ID(N''dbo.Usuarios'') AND i.is_unique=1 AND i.is_disabled=0
            AND i.has_filter=0 AND c.name=N''EmailAcceso''
            AND NOT EXISTS(SELECT 1 FROM sys.index_columns extra
                WHERE extra.object_id=i.object_id AND extra.index_id=i.index_id AND extra.key_ordinal>1))
        CREATE UNIQUE INDEX UX_Usuarios_EmailAcceso_Hosting ON dbo.Usuarios(EmailAcceso);
',N'@Id INT',@Id=@Inicial;
-- Ninguna columna recibe un DEFAULT de barberia: cada alta debe indicar su propietario.
