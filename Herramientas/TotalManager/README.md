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

La cuenta global administra locales desde su panel; no adopta una barbería para
operar como personal. Las altas normales no permiten crear nuevos TotalManager.
La gestión posterior de más empleados y el cambio de contraseña desde la aplicación
siguen pendientes.
