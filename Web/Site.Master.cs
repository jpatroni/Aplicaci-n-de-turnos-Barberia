using System;
using Dominio;
using System.Web.UI;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class Site : MasterPage
    {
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
            bool sesionIniciada = Session["PerfilUsuario"] is PerfilUsuario;
            menuIngresar.Visible = !sesionIniciada;
            menuRegistrarse.Visible = !sesionIniciada && !string.IsNullOrEmpty(DestinoRegistro);
            menuCerrarSesion.Visible = sesionIniciada;
            menuMiCuenta.Visible = sesionIniciada;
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
            if (string.IsNullOrWhiteSpace(Page.Title))
                Page.Title = "BarberUP";
            else if (Page.Title.IndexOf("BarberUP", StringComparison.OrdinalIgnoreCase) < 0)
                Page.Title += " · BarberUP";
            base.OnPreRender(e);
        }
    }
}
