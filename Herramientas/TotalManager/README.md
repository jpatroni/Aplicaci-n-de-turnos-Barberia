# Primer acceso TotalManager

Esta herramienta crea la primera cuenta global. No convierte una cuenta existente
en TotalManager y se niega a crear otra si ya existe una. La web no tiene una ruta
pública de configuración ni crea cuentas al arrancar.

Para preparar el ejecutable desde la raíz del repositorio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Herramientas/TotalManager/InicializarTotalManager.csproj /t:Build /p:Configuration=Debug /v:minimal /nologo
```

Abrir `ConfigurarTotalManager.cmd` en esta carpeta. Pide el correo y la contraseña
dos veces en la computadora. La contraseña no se muestra ni se guarda en archivos;
en SQL se registra su hash PBKDF2. Solo trabaja sobre `BarberiaDB` local.

Después, ingresar por `Ingresar.aspx` con esa cuenta. El login dirige a
`TotalManager.aspx`. El panel permite:

- Crear un local con nombre y enlace único.
- Crear su cuenta de Administración y, opcionalmente, una cuenta de Recepción.
- Copiar el enlace público para entregarlo al cliente.
- Pausar y reactivar el local conservando sus datos.

El local y las cuentas se crean en una transacción. Los perfiles 2 y 3 los fija el
servidor y pertenecen al ID de local recién creado. Un correo existente no se
promociona ni se mueve. Los correos de acceso siguen siendo globalmente únicos.

Para otra base, el operador puede definir `BARBERUP_DB_CONNECTION` en su proceso y
ejecutar el programa con `--servidor`. No pasar una conexión o contraseña como
argumento de comando. El esquema multitenant debe estar preparado previamente.
No ejecutar esta inicialización en el hosting mientras su migración esté pendiente.

## Acceso inicial de barberup.online

Con la actualización del hosting completada, abrir en la computadora
`ConfigurarTotalManagerHosting.cmd`. Es un acceso distinto del local: apunta a
`sql5106.site4now.net`, base `db_ad2132_barberup`, usuario SQL
`db_ad2132_barberup_admin`.

1. Escribir la contraseña de SQL del hosting, la misma que se usa en SSMS. La
   entrada queda oculta; Escape cancela. No compartirla en el chat.
2. La herramienta comprueba la conexión cifrada con validación del certificado,
   el nombre de la base, la migración `20261226_multitenant_v1` y que todavía no
   exista un TotalManager. Esta comprobación solo lee datos.
3. Ingresar el correo de acceso y una contraseña nueva, dos veces. Al completar
   estos datos se crea la primera cuenta global mediante la inicialización
   existente. No enviar la contraseña por chat ni reutilizar la de SQL.
4. Esperar `TotalManager creado`. Luego usar esos datos en `Ingresar.aspx` cuando
   termine el mantenimiento.

La conexión se mantiene en memoria del proceso y su variable se restaura al
terminar. No se guarda en archivos, variables de Windows de usuario/máquina ni
argumentos del comando. Esta herramienta no configura la conexión del pool del
hosting y no se sube al sitio. Si falla la conexión o el certificado, se detiene;
no desactiva la validación TLS ni cambia a la base local.

### Reemplazar la conexión del pool después de cambiar la clave SQL

Abrir `PrepararConexionHosting.cmd` en la PC e ingresar la nueva contraseña de
SQL de forma oculta. Comprueba el destino y la migración con consultas de lectura;
funciona aunque TotalManager ya esté creado. No crea cuentas ni modifica SQL.

Si la comprobación termina bien, prepara la cadena con `SqlConnectionStringBuilder`
para conservar correctamente contraseñas con separadores o comillas y la copia al
portapapeles, sin imprimirla ni escribir archivos. Usa los formatos documentados
por [Microsoft](https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats)
con DWORD cero para excluir ese contenido del historial de Windows y de Cloud
Clipboard. No controla otros programas de administración del portapapeles.

En SmarterASP, Pool Manager → Variables de entorno, reemplazar
`BARBERUP_DB_CONNECTION`: el panel actual muestra eliminar y agregar. Eliminar
únicamente esa entrada, volver a escribir su nombre y pegar la conexión en Valor.
No copiar nuevamente el nombre de la variable después de preparar la conexión,
porque eso reemplaza el portapapeles. Guardar, reiniciar el pool si corresponde y
probar la web. No enviar una captura del valor ni pegarlo en el chat. La herramienta
solo prepara el valor; la operadora realiza y comprueba el cambio en el panel.

La cuenta global administra locales desde su panel; no adopta una barbería para
operar como personal. Las altas normales no permiten crear nuevos TotalManager.
La gestión posterior de más empleados y el cambio de contraseña desde la aplicación
siguen pendientes.
