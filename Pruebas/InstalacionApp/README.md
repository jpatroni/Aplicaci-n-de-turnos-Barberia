# Acceso de BarberUP desde la pantalla de inicio

Comportamientos del botón, consentimiento, instrucciones de iPhone/iPad,
rechazo de instalación, aplicación ya abierta, almacenamiento bloqueado,
instalación desde el navegador y sugerencias independientes para cada local:

```powershell
node --test Pruebas/InstalacionApp/instalar-app.test.cjs
```

Con IIS Express y la base local ya disponibles, se comprueban el manifiesto
real del local, los tamaños reales de los PNG, la MasterPage procesada por
ASP.NET, el acceso sin local, enlaces inválidos y métodos HTTP. Solo hace
consultas de lectura. El segundo argumento es un slug activo de la base local:

```powershell
node Pruebas/InstalacionApp/verificar-http.cjs http://localhost:62222/ barberup
```

Estas pruebas no instalan la aplicación en un dispositivo. Antes de anunciar
la función publicada, verificar en Android/Chrome y en iPhone/Safari con el
enlace HTTPS de una barbería y comprobar que el ícono vuelve al mismo local.
El aviso nativo depende del navegador y puede requerir interacción previa;
el botón ofrece instrucciones cuando ese aviso todavía no está disponible.

## Comprobación del sitio publicado

```powershell
node Pruebas/InstalacionApp/verificar-publicacion.cjs
```

Solo lee el dominio HTTPS fijo `barberup.online` con GET/HEAD. Comprueba página,
manifiesto, íconos, recursos, navegación pública y métodos sin enviar mensajes
ni crear cuentas o reservas. El 28/12/2026 completó 18 controles correctamente
después de publicar el paquete y retirar el mantenimiento.
