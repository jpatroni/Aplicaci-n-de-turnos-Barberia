using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia.Seguridad
{
    // El contexto es de la peticion: una URL de otro local no cambia la cuenta.
    public class PaginaBarberia : Page
    {
        protected Barberia BarberiaActual { get; private set; }
        protected int BarberiaId { get { return BarberiaActual.Id; } }
        protected string NombreBarberia { get { return Server.HtmlEncode(BarberiaActual.Nombre); } }

        // Solo las pantallas públicas indican una ruta: sin enlace, abren el último local visitado o el único activo.
        protected virtual string RutaPublicaSinEnlace { get { return null; } }

        protected override void OnPreInit(EventArgs e)
        {
            try
            {
                Usuario cuenta = SesionBarberia.Validar(Context);
                BarberiaActual = NavegacionBarberia.Obtener(this);
                if (BarberiaActual == null)
                {
                    if (cuenta == null && RouteData.Values["barberia"] == null)
                    {
                        var local = RutaPublicaSinEnlace == null ? null : NavegacionBarberia.LocalSinEnlace(this);
                        Response.Redirect(local == null ? "~/Ingresar.aspx"
                            : GetRouteUrl(RutaPublicaSinEnlace, new { barberia = local.Slug }));
                        return;
                    }
                    throw new HttpException(404, "No se encontró una barbería disponible para este enlace.");
                }
                if (cuenta != null && cuenta.BarberiaId != BarberiaId)
                    throw new HttpException(403, "Tu cuenta no pertenece a la barbería de este enlace.");

                NavegacionBarberia.RecordarEnlace(this, BarberiaActual);
                string token = Session["TokenFormularioBarberia"] as string;
                if (string.IsNullOrEmpty(token))
                {
                    token = Guid.NewGuid().ToString("N");
                    Session["TokenFormularioBarberia"] = token;
                }
                ViewStateUserKey = token + ":" + BarberiaId + ":" + (cuenta == null ? 0 : cuenta.Id);
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
            }
            catch (SqlException ex)
            {
                Trace.Warn("Barberia", "No se pudo verificar el contexto del local.", ex);
                throw new HttpException(503, "No pudimos verificar la barbería. Intentá nuevamente.");
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("Barberia", "No se pudo consultar la configuración del local.", ex);
                throw new HttpException(503, "No pudimos verificar la barbería. Intentá nuevamente.");
            }
            base.OnPreInit(e);
        }

    }
}
