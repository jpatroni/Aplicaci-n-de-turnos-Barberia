using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia.Seguridad
{
    public class PaginaTotalManager : Page
    {
        protected int TotalManagerId { get; private set; }

        protected override void OnPreInit(EventArgs e)
        {
            if (Session["PerfilUsuario"] == null)
            {
                Response.Redirect("~/Ingresar.aspx");
                return;
            }
            if (!(Session["PerfilUsuario"] is PerfilUsuario perfil) || perfil != PerfilUsuario.TotalManager
                || !(Session["UsuarioId"] is int id) || id <= 0 || Session["BarberiaId"] != null
                || Session["Cliente"] != null || Session["ClienteId"] != null)
                throw new HttpException(403, "Esta pantalla es exclusiva de TotalManager.");
            try
            {
                var cuenta = new UsuarioDatos().BuscarTotalManagerPorId(id);
                if (cuenta == null || !(Session["VersionCredenciales"] is int version) || version != cuenta.VersionCredenciales)
                {
                    Session.Clear();
                    throw new HttpException(403, "Tu acceso cambió. Volvé a ingresar.");
                }
            }
            catch (SqlException) { throw new HttpException(503, "No pudimos verificar tu acceso. Intentá nuevamente."); }
            catch (ConfigurationErrorsException) { throw new HttpException(503, "No pudimos verificar tu acceso. Intentá nuevamente."); }
            TotalManagerId = id;
            string token = Session["TokenFormularioTotalManager"] as string;
            if (string.IsNullOrEmpty(token))
            {
                token = Guid.NewGuid().ToString("N");
                Session["TokenFormularioTotalManager"] = token;
            }
            ViewStateUserKey = token + ":TotalManager:" + id;
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            base.OnPreInit(e);
        }
    }
}
