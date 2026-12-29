using System;
using System.Globalization;
using System.Web;
using System.Web.UI;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia.Seguridad
{
    public static class NavegacionBarberia
    {
        private const string ClaveContexto = "BarberiaValidadaEnLaPeticion";
        private const string CookieUltimoEnlace = "BarberUP.UltimoEnlace";

        // Guarda solo el enlace público del último local visitado. No identifica cuentas ni da permisos.
        public static void RecordarEnlace(Page pagina, Barberia barberia)
        {
            if (barberia == null || pagina.RouteData.Values["barberia"] == null) return;
            pagina.Response.Cookies.Set(new HttpCookie(CookieUltimoEnlace, barberia.Slug)
            {
                HttpOnly = true,
                Secure = pagina.Request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Path = pagina.ResolveUrl("~/"),
                Expires = DateTime.UtcNow.AddDays(180)
            });
        }

        // Local para una visita sin enlace. La cookie puede modificarse: SQL confirma que el local esté activo.
        public static Barberia LocalSinEnlace(Page pagina)
        {
            var datos = new BarberiaDatos();
            return datos.BuscarPublicaPorSlug(pagina.Request.Cookies[CookieUltimoEnlace]?.Value)
                // Mientras haya una sola barbería activa. Al publicar la segunda, vuelve a mostrarse el ingreso.
                ?? datos.BuscarUnicaActiva();
        }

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
