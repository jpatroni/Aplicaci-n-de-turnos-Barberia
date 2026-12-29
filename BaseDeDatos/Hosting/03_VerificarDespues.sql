-- Solo lectura; no crea cuentas ni activa procesadores.
SET NOCOUNT ON;
IF DB_NAME()<>N'db_ad2132_barberup'
    THROW 51000,'Selecciona db_ad2132_barberup antes de ejecutar este archivo.',1;
IF EXISTS(SELECT 1 FROM(VALUES(N'Barberias'),(N'ConfiguracionBarberias'),(N'ControlIntentosIngreso'),
    (N'RecuperacionesContrasena'),(N'IntentosRecuperacion'),(N'CorreosRecuperacion'),
    (N'RecordatoriosTurnos'),(N'PreferenciasWhatsAppClientes'),(N'RecordatoriosWhatsApp')) AS r(Tabla)
    WHERE OBJECT_ID(N'dbo.'+r.Tabla,N'U') IS NULL)
    THROW 51030,'Faltan tablas de la actualizacion. No publiques aun.',1;
IF COL_LENGTH(N'dbo.Usuarios',N'VersionCredenciales') IS NULL
    OR COL_LENGTH(N'dbo.Turnos',N'AgendaActualizadaUtc') IS NULL
    OR COL_LENGTH(N'dbo.Barberias',N'Slug') IS NULL
    THROW 51031,'Faltan columnas de la actualizacion. No publiques aun.',1;

EXEC sys.sp_executesql N'
    IF EXISTS(SELECT 1 FROM dbo.Clientes c LEFT JOIN dbo.Barberias b ON b.Id=c.BarberiaId WHERE b.Id IS NULL)
       OR EXISTS(SELECT 1 FROM dbo.Barberos c LEFT JOIN dbo.Barberias b ON b.Id=c.BarberiaId WHERE b.Id IS NULL)
       OR EXISTS(SELECT 1 FROM dbo.Servicios c LEFT JOIN dbo.Barberias b ON b.Id=c.BarberiaId WHERE b.Id IS NULL)
        THROW 51032,''Hay registros sin una barberia valida.'',1;
    IF EXISTS(SELECT 1 FROM dbo.Usuarios u LEFT JOIN dbo.Barberias b ON b.Id=u.BarberiaId
        LEFT JOIN dbo.Clientes c ON c.Id=u.ClienteId AND c.BarberiaId=u.BarberiaId
        WHERE u.Perfil NOT IN(1,2,3,4)
           OR (u.Perfil IN(1,2,3) AND b.Id IS NULL)
           OR (u.Perfil=4 AND (u.BarberiaId IS NOT NULL OR u.ClienteId IS NOT NULL))
           OR (u.Perfil=1 AND c.Id IS NULL)
           OR (u.Perfil IN(2,3) AND u.ClienteId IS NOT NULL))
        THROW 51033,''Hay cuentas con relaciones incompatibles.'',1;
    IF EXISTS(SELECT 1 FROM dbo.Turnos t
        LEFT JOIN dbo.Clientes c ON c.Id=t.ClienteId AND c.BarberiaId=t.BarberiaId
        LEFT JOIN dbo.Barberos b ON b.Id=t.BarberoId AND b.BarberiaId=t.BarberiaId
        LEFT JOIN dbo.Servicios s ON s.Id=t.ServicioId AND s.BarberiaId=t.BarberiaId
        WHERE c.Id IS NULL OR b.Id IS NULL OR s.Id IS NULL)
        THROW 51034,''Hay turnos con participantes de otro local.'',1;
';

DECLARE @Relaciones TABLE(Nombre SYSNAME);
INSERT @Relaciones VALUES
    (N'FK_Clientes_Barberias'),(N'FK_Barberos_Barberias'),(N'FK_Servicios_Barberias'),
    (N'FK_Usuarios_Barberias'),(N'FK_Usuarios_ClienteBarberia'),
    (N'FK_Turnos_Barberias'),(N'FK_Turnos_ClienteBarberia'),(N'FK_Turnos_BarberoBarberia'),(N'FK_Turnos_ServicioBarberia'),
    (N'FK_Recordatorio_Turno'),(N'FK_Recordatorio_Cliente'),(N'FK_Recordatorio_Barbero'),(N'FK_Recordatorio_Servicio'),
    (N'FK_PreferenciasWhatsApp_Cliente'),(N'FK_PreferenciasWhatsApp_Usuario'),
    (N'FK_RecordatorioWA_Turno'),(N'FK_RecordatorioWA_Cliente'),(N'FK_RecordatorioWA_Barbero'),(N'FK_RecordatorioWA_Servicio');
IF EXISTS(SELECT 1 FROM @Relaciones r LEFT JOIN sys.foreign_keys f
    ON f.object_id=OBJECT_ID(N'dbo.'+r.Nombre,N'F') WHERE f.object_id IS NULL)
    THROW 51035,'Faltan relaciones de aislamiento. No publiques aun.',1;
IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id IN(
    OBJECT_ID(N'dbo.Clientes'),OBJECT_ID(N'dbo.Barberos'),OBJECT_ID(N'dbo.Servicios'),
    OBJECT_ID(N'dbo.Usuarios'),OBJECT_ID(N'dbo.Turnos'),OBJECT_ID(N'dbo.PreferenciasWhatsAppClientes'),
    OBJECT_ID(N'dbo.RecordatoriosTurnos'),OBJECT_ID(N'dbo.RecordatoriosWhatsApp'))
    AND (is_disabled=1 OR is_not_trusted=1))
    THROW 51035,'Hay relaciones deshabilitadas o sin verificar. No publiques aun.',1;
IF EXISTS(SELECT 1 FROM (VALUES(N'CK_Usuarios_Perfil'),(N'CK_Usuarios_PerfilCliente'),(N'CK_Usuarios_PerfilBarberia')) r(Nombre)
    WHERE OBJECT_ID(N'dbo.'+r.Nombre,N'C') IS NULL)
    THROW 51036,'Faltan restricciones de perfiles.',1;
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id IN(
    OBJECT_ID(N'dbo.Usuarios'),OBJECT_ID(N'dbo.Clientes'),OBJECT_ID(N'dbo.Barberias'))
    AND (is_disabled=1 OR is_not_trusted=1))
    THROW 51036,'Hay restricciones deshabilitadas o sin verificar.',1;

EXEC sys.sp_executesql N'
    SELECT DB_NAME() AS BaseDeDatos,N''Estructura preparada'' AS Resultado,
        (SELECT COUNT_BIG(*) FROM dbo.Barberias) AS Barberias,
        (SELECT COUNT_BIG(*) FROM dbo.Clientes) AS Clientes,
        (SELECT COUNT_BIG(*) FROM dbo.Usuarios) AS Usuarios,
        (SELECT COUNT_BIG(*) FROM dbo.Barberos) AS Barberos,
        (SELECT COUNT_BIG(*) FROM dbo.Servicios) AS Servicios,
        (SELECT COUNT_BIG(*) FROM dbo.Turnos) AS Turnos;
';
