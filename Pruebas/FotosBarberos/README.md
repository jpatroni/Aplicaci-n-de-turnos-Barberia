# Pruebas de fotos por barbería

Pruebas ejecutables en Windows con .NET Framework 4.8, Visual Studio y SQL Express.
Usan el almacén real de fotos y `BarberoDatos`, sin crear cuentas de personal ni
alterar permisos. La base habitual y los archivos de la aplicación no se modifican.

Desde la raíz del repositorio:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' Pruebas/FotosBarberos/FotosBarberos.csproj /t:Build /p:Configuration=Debug /v:minimal /nologo
& '.\Pruebas\FotosBarberos\bin\Debug\PruebasFotosBarberos.exe'
```

El ejecutable crea su propia carpeta temporal y una base `BarberUP_Fotos_Test_`
con una marca aleatoria validada. Solo contiene metadatos públicos de dos locales
y barberos. Elimina ambos recursos al finalizar, incluso ante un fallo de prueba.

Las 43 comprobaciones cubren rutas propias y ajenas, traversal, URLs externas,
archivos inexistentes, compatibilidad con fotos anteriores, contenido y extensión,
tamaños declarados y reales, límites de dimensiones, conversión de PNG, reducción,
eliminación de EXIF real y compensación del archivo cuando falla el guardado SQL.

Las consultas SQL comprueban que una foto anterior solo se conserva en su fila,
que no se asignan fotos de otro local y que un ID ajeno no se modifica. No se
certifica aquí el POST multipart de una carga desde Administración; requiere una
sesión de personal autorizada y un entorno de integración para ese recorrido.
Ese recorrido se verificó posteriormente en `Pruebas/TotalManagerHttp`, con una
cuenta de Administración creada desde el panel normal de TotalManager.

`resultado-2026-12-14.json` registra el resultado y las verificaciones HTTP locales.
