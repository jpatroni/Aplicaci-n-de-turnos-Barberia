using System;

namespace Aplicación_de_turnos_Barberia.Presentacion
{
    // Las fotos son presentación; los nombres, precios y tiempos vienen de Datos.
    public static class ImagenesServicios
    {
        public static string ObtenerRuta(string nombre)
        {
            string servicio = (nombre ?? string.Empty).Trim();
            if (servicio.IndexOf("barba", StringComparison.OrdinalIgnoreCase) >= 0)
                return servicio.IndexOf(" y ", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "~/Imagenes/corte-barba.jpg" : "~/Imagenes/corte-de-barba.jpg";
            if (servicio.IndexOf("pelo", StringComparison.OrdinalIgnoreCase) >= 0
                || servicio.IndexOf("corte", StringComparison.OrdinalIgnoreCase) >= 0)
                return "~/Imagenes/corte-pelo.jpg";
            return "~/Imagenes/barberup-intro-poster.jpg";
        }
    }
}
