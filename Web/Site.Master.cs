using System;
using Dominio;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class Site : MasterPage
    {
        protected Barberia LocalActual { get { return NavegacionBarberia.Obtener(Page); } }
        protected string NombreLocal { get { return Server.HtmlEncode(LocalActual?.Nombre ?? "BarberUP"); } }
        protected string UrlManifiestoAplicacion { get { return ResolveUrl("~/Aplicacion.ashx") + "?local=" + Server.UrlEncode(LocalActual?.Slug ?? string.Empty); } }
        protected string TelefonoLocal { get { return string.IsNullOrEmpty(LocalActual?.Telefono) ? string.Empty : "+" + LocalActual.Telefono; } }
        protected string UrlWhatsAppLocal { get { return string.IsNullOrEmpty(LocalActual?.WhatsApp) ? string.Empty : "https://wa.me/" + LocalActual.WhatsApp; } }
        protected string UrlInstagramLocal { get { return string.IsNullOrEmpty(LocalActual?.Instagram) ? string.Empty : "https://www.instagram.com/" + LocalActual.Instagram + "/"; } }
        public string DestinoInicio { get { return NavegacionBarberia.Url(Page, "Inicio"); } }
        public string DestinoServicios { get { return NavegacionBarberia.Url(Page, "Servicios"); } }
        public string DestinoIngreso { get { return NavegacionBarberia.Url(Page, "Ingreso"); } }
        public string DestinoReserva { get { return NavegacionBarberia.Url(Page, "Reserva"); } }
        protected string DestinoRegistro
        {
            get
            {
                return NavegacionBarberia.Url(Page, "Registro");
            }
        }

        public string DestinoCuenta
        {
            get
            {
                if (!(Session["PerfilUsuario"] is PerfilUsuario perfil))
                    return DestinoIngreso;
                if (perfil == PerfilUsuario.TotalManager) return ResolveUrl("~/TotalManager.aspx");
                if (perfil == PerfilUsuario.Administrador)
                    return ResolveUrl("~/Administracion.aspx");
                return perfil == PerfilUsuario.Recepcionista
                    ? ResolveUrl("~/Recepcion.aspx") : NavegacionBarberia.Url(Page, "Cuenta");
            }
        }

        public string DestinoTurnos
        {
            get
            {
                if (!(Session["PerfilUsuario"] is PerfilUsuario perfil))
                    return DestinoIngreso;
                return perfil == PerfilUsuario.Cliente
                    ? NavegacionBarberia.Url(Page, "Cuenta") + "#mis-turnos" : ResolveUrl("~/AgendaRecepcion.aspx");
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
                    if (perfil == PerfilUsuario.TotalManager) return "TotalManager";
                }
                return "Mi cuenta";
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            PrepararMetadatosInstalacion();
            bool sesionIniciada = Session["PerfilUsuario"] is PerfilUsuario;
            menuIngresar.Visible = !sesionIniciada;
            menuRegistrarse.Visible = !sesionIniciada && !string.IsNullOrEmpty(DestinoRegistro);
            menuCerrarSesion.Visible = sesionIniciada;
            menuMiCuenta.Visible = sesionIniciada;
        }

        private void PrepararMetadatosInstalacion()
        {
            if (LocalActual == null) return;
            var manifiesto = new HtmlLink { Href = UrlManifiestoAplicacion };
            manifiesto.Attributes["rel"] = "manifest";
            metadatosInstalacionApp.Controls.Add(manifiesto);
            metadatosInstalacionApp.Controls.Add(new HtmlMeta { Name = "apple-mobile-web-app-capable", Content = "yes" });
            metadatosInstalacionApp.Controls.Add(new HtmlMeta { Name = "mobile-web-app-capable", Content = "yes" });
            metadatosInstalacionApp.Controls.Add(new HtmlMeta { Name = "apple-mobile-web-app-title", Content = LocalActual.Nombre });
            var icono = new HtmlLink { Href = ResolveUrl("~/Imagenes/app-180.png") };
            icono.Attributes["rel"] = "apple-touch-icon";
            icono.Attributes["sizes"] = "180x180";
            metadatosInstalacionApp.Controls.Add(icono);
        }

        protected void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            string destino = DestinoInicio;
            Session.Clear();
            Session.Abandon();
            Response.Redirect(destino, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected override void OnPreRender(EventArgs e)
        {
            if (LocalActual != null && (Page.Title ?? string.Empty).IndexOf(LocalActual.Nombre, StringComparison.OrdinalIgnoreCase) < 0)
                Page.Title = (Page.Title ?? string.Empty) + " · " + LocalActual.Nombre;
            if (string.IsNullOrWhiteSpace(Page.Title))
                Page.Title = "BarberUP";
            else if (Page.Title.IndexOf("BarberUP", StringComparison.OrdinalIgnoreCase) < 0)
                Page.Title += " · BarberUP";
            base.OnPreRender(e);
        }
    }
}
