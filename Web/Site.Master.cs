using System;
using Dominio;
using System.Web.UI;

namespace Aplicación_de_turnos_Barberia
{
    public partial class Site : MasterPage
    {
        protected string DestinoRegistro
        {
            get
            {
                object slug = Page.RouteData.Values["barberia"];
                return slug == null ? string.Empty
                    : Page.GetRouteUrl("RegistroBarberia", new { barberia = slug });
            }
        }

        public string DestinoCuenta
        {
            get
            {
                if (!(Session["PerfilUsuario"] is PerfilUsuario perfil))
                    return ResolveUrl("~/Ingresar.aspx");
                if (perfil == PerfilUsuario.Administrador)
                    return ResolveUrl("~/Administracion.aspx");
                return ResolveUrl(perfil == PerfilUsuario.Recepcionista
                    ? "~/Recepcion.aspx" : "~/MiCuenta.aspx");
            }
        }

        public string DestinoTurnos
        {
            get
            {
                if (!(Session["PerfilUsuario"] is PerfilUsuario perfil))
                    return ResolveUrl("~/Ingresar.aspx");
                return ResolveUrl(perfil == PerfilUsuario.Cliente
                    ? "~/MiCuenta.aspx#mis-turnos" : "~/AgendaRecepcion.aspx");
            }
        }

        protected string TextoCuenta
        {
            get
            {
                if (Session["PerfilUsuario"] is PerfilUsuario perfil)
                {
                    if (perfil == PerfilUsuario.Administrador) return "Administración";
                    if (perfil == PerfilUsuario.Recepcionista) return "Recepción";
                }
                return "Mi cuenta";
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            bool sesionIniciada = Session["PerfilUsuario"] is PerfilUsuario;
            menuIngresar.Visible = !sesionIniciada;
            menuRegistrarse.Visible = !sesionIniciada && !string.IsNullOrEmpty(DestinoRegistro);
            menuCerrarSesion.Visible = sesionIniciada;
            menuMiCuenta.Visible = sesionIniciada;
        }

        protected void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect("~/Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected override void OnPreRender(EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Page.Title))
                Page.Title = "BarberUP";
            else if (Page.Title.IndexOf("BarberUP", StringComparison.OrdinalIgnoreCase) < 0)
                Page.Title += " · BarberUP";
            base.OnPreRender(e);
        }
    }
}
