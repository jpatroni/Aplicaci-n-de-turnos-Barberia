using System;
using System.Globalization;
using System.Web.UI;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia.Seguridad
{
    public static class NavegacionBarberia
    {
        private const string ClaveContexto = "BarberiaValidadaEnLaPeticion";

        public static void Establecer(Page pagina, Barberia barberia)
        {
            System.Web.HttpContext.Current.Items[ClaveContexto] = barberia;
        }

        public static Barberia Obtener(Page pagina)
        {
            var actual = System.Web.HttpContext.Current.Items[ClaveContexto] as Barberia;
            if (actual != null) return actual;

            string slug = Convert.ToString(pagina.RouteData.Values["barberia"], CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(slug))
                actual = new BarberiaDatos().BuscarPublicaPorSlug(slug);
            else if (pagina.Session["PerfilUsuario"] is PerfilUsuario
                && pagina.Session["BarberiaId"] is int id && id > 0)
                actual = new BarberiaDatos().BuscarActivaPorId(id);

            if (actual != null) Establecer(pagina, actual);
            return actual;
        }

        public static string Url(Page pagina, string destino)
        {
            var barberia = Obtener(pagina);
            if (barberia == null)
                return destino == "Registro" ? string.Empty : pagina.ResolveUrl(RutaFisica(destino));

            return pagina.GetRouteUrl(destino + "Barberia", new { barberia = barberia.Slug });
        }

        private static string RutaFisica(string destino)
        {
            switch (destino)
            {
                case "Inicio": return "~/Default.aspx";
                case "Servicios": return "~/Servicios.aspx";
                case "Ingreso": return "~/Ingresar.aspx";
                case "Recuperacion": return "~/RecuperarContrasena.aspx";
                case "Reserva": return "~/ReservarTurno.aspx";
                case "Cuenta": return "~/MiCuenta.aspx";
                case "Avisos": return "~/AvisosTurnos.aspx";
                case "RegistroExitoso": return "~/RegistroExitoso.aspx";
                default: throw new ArgumentException("Destino de navegación desconocido.", nameof(destino));
            }
        }
    }
}
