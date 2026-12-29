# Prueba de migración del hosting

Desde la raíz del repositorio:

```powershell
pwsh -NoProfile -File BaseDeDatos/Hosting/GenerarActualizacion.ps1
& 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/MSBuild.exe' Pruebas/MigracionHosting/MigracionHosting.csproj /t:Build /p:Configuration=Debug /v:minimal /nologo
& 'Pruebas/MigracionHosting/bin/Debug/PruebasMigracionHosting.exe'
```

Requiere SQL Express local y herramientas .NET Framework 4.8 de Visual Studio. Crea y elimina una base cuyo nombre validado comienza con `BarberUP_HostMig_Test_`. Cambia la variable de conexión únicamente durante su proceso y luego la restaura.

Usa el esquema original 05 y datos ficticios para verificar:

- Rechazo de una base distinta y diagnóstico de lectura.
- Rollback de datos y DDL ante un fallo intermedio inyectado solo en la copia de prueba.
- Rechazo de perfiles incompatibles.
- Conservación de todos los campos originales, incluidos hashes y perfiles; lectura con la capa Datos actual.
- Asignación al local inicial, enlace público y ausencia de envíos o consentimientos inventados.
- Creación posterior de TotalManager y un segundo local mediante las clases de la aplicación.
- Repetición sin duplicados, cambios de propietario ni reinicio de versiones.
- Rechazo SQL de relaciones cruzadas y detección de una relación de aislamiento eliminada.

`resultado.json` contiene los nombres de las comprobaciones y la confirmación de limpieza, sin credenciales. No realiza llamadas al hosting ni envía mensajes.
