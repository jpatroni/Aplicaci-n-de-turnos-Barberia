using System;
using System.Web;
using System.Web.UI;

namespace Aplicación_de_turnos_Barberia.Seguridad
{
    public class PaginaRecuperacion : Page
    {
        protected override void OnPreInit(EventArgs e)
        {
            string nonce = Session["FormularioRecuperacion"] as string;
            if (string.IsNullOrEmpty(nonce))
            {
                nonce = Guid.NewGuid().ToString("N");
                Session["FormularioRecuperacion"] = nonce;
            }
            ViewStateUserKey = nonce + ":" + AppRelativeVirtualPath + ":"
                + Convert.ToString(RouteData.Values["barberia"]) + ":" + Request.QueryString["solicitud"];
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Headers["Referrer-Policy"] = "no-referrer";
            Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            base.OnPreInit(e);
        }
    }
}
