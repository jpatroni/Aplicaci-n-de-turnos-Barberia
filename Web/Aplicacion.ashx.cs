using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using Datos;

namespace Aplicación_de_turnos_Barberia
{
    // Solo publica el nombre y el enlace público del local. No requiere sesión.
    public sealed class Aplicacion : IHttpHandler
    {
        public bool IsReusable { get { return true; } }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.ContentType = "application/manifest+json";
            context.Response.ContentEncoding = Encoding.UTF8;
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";

            bool esHead = string.Equals(context.Request.HttpMethod, "HEAD", StringComparison.Ordinal);
            if (!esHead && !string.Equals(context.Request.HttpMethod, "GET", StringComparison.Ordinal))
            {
                context.Response.StatusCode = 405;
                context.Response.Headers["Allow"] = "GET, HEAD";
                return;
            }

            try
            {
                var local = new BarberiaDatos().BuscarPublicaPorSlug(context.Request.QueryString["local"]);
                if (local == null)
                {
                    context.Response.StatusCode = 404;
                    context.Response.TrySkipIisCustomErrors = true;
                    return;
                }

                string raiz = VirtualPathUtility.ToAbsolute("~/");
                string inicio = raiz + "b/" + Uri.EscapeDataString(local.Slug);
                var manifiesto = new
                {
                    id = inicio,
                    name = local.Nombre + " · BarberUP",
                    short_name = local.Nombre,
                    description = "Reservá tu turno y consultá tus próximas visitas en " + local.Nombre + ".",
                    lang = "es-AR",
                    start_url = inicio,
                    // Incluye las páginas Web Forms a las que conduce la navegación.
                    // El aislamiento de cuentas continúa a cargo de las validaciones del servidor.
                    scope = raiz,
                    display = "standalone",
                    background_color = "#121212",
                    theme_color = "#121212",
                    prefer_related_applications = false,
                    icons = new[]
                    {
                        new { src = raiz + "Imagenes/app-192.png", sizes = "192x192", type = "image/png", purpose = "any" },
                        new { src = raiz + "Imagenes/logo-barberia.png", sizes = "512x512", type = "image/png", purpose = "any" }
                    }
                };
                if (!esHead)
                    context.Response.Write(new JavaScriptSerializer().Serialize(manifiesto));
            }
            catch (SqlException)
            {
                context.Response.StatusCode = 503;
                context.Response.TrySkipIisCustomErrors = true;
            }
            catch (ConfigurationErrorsException)
            {
                context.Response.StatusCode = 503;
                context.Response.TrySkipIisCustomErrors = true;
            }
        }
    }
}
