SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    -- La reserva es corta y atómica, incluso entre procesos Web/API distintos.
    -- No se mantiene este bloqueo mientras se consulta/verifica la contraseña.
    DECLARE @Bloqueo INT;
    EXEC @Bloqueo = sys.sp_getapplock
        @Resource=N'BarberUP:ControlIntentosIngreso:v1', @LockMode='Exclusive',
        @LockOwner='Transaction', @LockTimeout=3000;
    IF @Bloqueo < 0 THROW 51010, 'No se pudo controlar el ingreso.', 1;

    DECLARE @Ahora DATETIME2(3)=SYSUTCDATETIME();
    DELETE TOP(500) FROM dbo.ControlIntentosIngreso WHERE VenceUtc<=@Ahora;
    DECLARE @IntentosCorreo INT=0, @IntentosOrigen INT=0,
        @VenceCorreo DATETIME2(3), @VenceOrigen DATETIME2(3), @Espera INT=0;
    SELECT @IntentosCorreo=Intentos, @VenceCorreo=VenceUtc
        FROM dbo.ControlIntentosIngreso WHERE Tipo=1 AND Huella=@Correo AND VenceUtc>@Ahora;
    SELECT @IntentosOrigen=Intentos, @VenceOrigen=VenceUtc
        FROM dbo.ControlIntentosIngreso WHERE Tipo=2 AND Huella=@Origen AND VenceUtc>@Ahora;

    IF @IntentosCorreo>=10 SET @Espera=DATEDIFF(SECOND,@Ahora,@VenceCorreo)+1;
    IF @IntentosOrigen>=100 AND DATEDIFF(SECOND,@Ahora,@VenceOrigen)+1>@Espera
        SET @Espera=DATEDIFF(SECOND,@Ahora,@VenceOrigen)+1;

    IF @Espera=0
    BEGIN
        IF @IntentosCorreo=0
        BEGIN
            DELETE FROM dbo.ControlIntentosIngreso WHERE Tipo=1 AND Huella=@Correo;
            INSERT dbo.ControlIntentosIngreso(Tipo,Huella,Intentos,VenceUtc)
                VALUES(1,@Correo,1,DATEADD(MINUTE,15,@Ahora));
        END
        ELSE UPDATE dbo.ControlIntentosIngreso SET Intentos=Intentos+1 WHERE Tipo=1 AND Huella=@Correo;
        IF @IntentosOrigen=0
        BEGIN
            DELETE FROM dbo.ControlIntentosIngreso WHERE Tipo=2 AND Huella=@Origen;
            INSERT dbo.ControlIntentosIngreso(Tipo,Huella,Intentos,VenceUtc)
                VALUES(2,@Origen,1,DATEADD(MINUTE,5,@Ahora));
        END
        ELSE UPDATE dbo.ControlIntentosIngreso SET Intentos=Intentos+1 WHERE Tipo=2 AND Huella=@Origen;
    END;
    COMMIT;
    SELECT CAST(CASE WHEN @Espera=0 THEN 1 ELSE 0 END AS BIT) AS Permitido, @Espera AS EsperaSegundos;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
