# Control de intentos de ingreso

Desde la raíz del repositorio, con Visual Studio y SQL Express local:

```powershell
& 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/MSBuild.exe' Pruebas/ControlIngreso/ControlIngreso.csproj /t:Build /p:Configuration=Debug /v:minimal /nologo
& 'Pruebas/ControlIngreso/bin/Debug/PruebasControlIngreso.exe'
```

Crea una base `BarberUP_Login_Test_<marca>`, aplica el esquema y la migración 15, usa cuentas ficticias e inicia su propio IIS Express en el puerto 53627. Al finalizar detiene únicamente ese proceso, elimina su base validando el nombre y restaura la variable de conexión anterior. No usa `BarberiaDB`, no necesita contraseñas reales y no envía mensajes.

Verifica cupos por cuenta y origen, normalización, 24 reservas concurrentes, persistencia entre instancias del control, repetición de migraciones sin reiniciar el cupo, vencimiento y limpieza. Los formularios Web Forms reales comprueban el cupo entre enlaces global/local, nuevas sesiones, encabezados de origen manipulados, Retry-After, falta de permisos tras un rechazo y el fallo seguro si SQL no puede aplicar el control.

El resultado se guarda en `resultado.json`, sin datos de cuentas reales ni valores de contraseñas. Las pruebas de la API incluyen respuestas 429/503 sin consultar credenciales y una prueba explícita con el proveedor SQL real, recreando el servidor para comprobar la persistencia:

```powershell
$env:BARBERUP_SQL_TEST_SERVER = '.\SQLEXPRESS'
dotnet run --project Barberia.Api.Tests -- -explicit on
```

La ejecución habitual de la API omite las dos pruebas SQL explícitas. Sus bases son locales y descartables; sus cuentas de autorización son ficticias.
