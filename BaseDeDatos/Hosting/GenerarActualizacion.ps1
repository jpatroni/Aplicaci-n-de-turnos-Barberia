[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$base='db_ad2132_barberup'
$local=Split-Path -Parent $PSScriptRoot
$salida=[Text.StringBuilder]::new()
[void]$salida.AppendLine(@'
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
'@)
function AgregarPaso([string]$nombre,[string]$texto) {
    [void]$salida.AppendLine("        PRINT N'"+$nombre.Replace("'","''")+"';")
    [void]$salida.AppendLine("        EXEC sys.sp_executesql N'"+$texto.Replace("'","''")+"';")
}
AgregarPaso 'Verificar estructura inicial' ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '01_VerificarAntes.sql')))
AgregarPaso 'Preparar la barberia inicial y asignar los datos existentes' ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'BaseInicial.sql.inc')))
$archivos=@('07_Local_TurnosPorBarberia.sql','08_Local_CuentasYClientesPorBarberia.sql',
    '09_Local_EnlacesDeRegistro.sql','10_Local_RecuperacionContrasenas.sql',
    '11_Local_RecordatoriosTurnos.sql','12_Local_PreferenciasWhatsApp.sql',
    '13_Local_RecordatoriosWhatsApp.sql','14_Local_ConfiguracionBarberias.sql',
    '15_Local_ControlIntentosIngreso.sql')
foreach($archivo in $archivos) {
    $texto=[IO.File]::ReadAllText((Join-Path $local $archivo))
    if(-not $texto.Contains("N'BarberiaDB'")){throw ('Falta el guard de contexto en '+$archivo)}
    # La adaptacion es explicita; los originales siguen restringidos a la base local.
    $texto=$texto.Replace("N'BarberiaDB'",("N'"+$base+"'"))
    $texto=$texto.Replace('No ejecutar en el hosting.','Adaptado para hosting por el generador.').Replace('No ejecutar en el hosting','Adaptado para hosting por el generador')
    AgregarPaso $archivo $texto
}
[void]$salida.AppendLine(@'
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
'@)
AgregarPaso 'Verificar el resultado' ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '03_VerificarDespues.sql')))
[void]$salida.AppendLine(@'
    COMMIT;
    SET LOCK_TIMEOUT -1;
    PRINT N'Actualizacion completa. Las cuentas conservan sus perfiles y contrasenas. TotalManager se configura por separado.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    SET LOCK_TIMEOUT -1;
    THROW;
END CATCH;
'@)
$ruta=Join-Path $PSScriptRoot '02_Actualizar.sql'
[IO.File]::WriteAllText($ruta,$salida.ToString(),[Text.UTF8Encoding]::new($true))
Write-Output ('Actualizacion generada: '+$ruta)
