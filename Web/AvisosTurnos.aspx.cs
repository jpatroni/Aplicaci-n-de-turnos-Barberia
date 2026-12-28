using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI.WebControls;
using Aplicación_de_turnos_Barberia.Seguridad;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia
{
    public partial class AvisosTurnos : PaginaBarberia
    {
        private int UsuarioId { get { return (int)Session["UsuarioId"]; } }
        private int VersionCredenciales { get { return (int)Session["VersionCredenciales"]; } }
        private string TokenEsperado { get { return Session["TokenFormularioBarberia"] + ":avisos:" + BarberiaId + ":" + UsuarioId; } }
        protected string UrlMiCuenta { get { return NavegacionBarberia.Url(this, "Cuenta"); } }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            ddlPaisWhatsApp.DataSource = CodigosTelefonicosPais.Todos;
            ddlPaisWhatsApp.DataTextField = "Etiqueta";
            ddlPaisWhatsApp.DataValueField = "Prefijo";
            ddlPaisWhatsApp.DataBind();
            ddlPaisWhatsApp.Items.Insert(0, new ListItem("Seleccioná un país", ""));
            ddlPaisWhatsApp.SelectedValue = "54";
        }

        protected override void OnPreInit(EventArgs e)
        {
            base.OnPreInit(e);
            if (Session["PerfilUsuario"] == null)
            {
                Response.Redirect(NavegacionBarberia.Url(this, "Ingreso"));
                return;
            }
            if (!(Session["PerfilUsuario"] is PerfilUsuario perfil) || perfil != PerfilUsuario.Cliente)
                throw new HttpException(403, "Esta pantalla es para clientes.");
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            hfTokenAvisos.Value = TokenEsperado;
            chkPermitirWhatsApp.Text = "Autorizo a " + NombreBarberia + " a enviarme recordatorios de mis turnos por WhatsApp.";
            if (!IsPostBack) CargarPreferencias();
        }

        private void CargarPreferencias()
        {
            try
            {
                var preferencia = new PreferenciaWhatsAppDatos().LeerPropia(UsuarioId, VersionCredenciales, BarberiaId);
                if (preferencia == null) throw new HttpException(403, "La cuenta no puede consultar estas preferencias.");
                CodigosTelefonicosPais.Separar(preferencia.Telefono, out string prefijo, out string nacional);
                ddlPaisWhatsApp.SelectedValue = prefijo;
                txtWhatsApp.Text = nacional;
                chkPermitirWhatsApp.Checked = preferencia.PermiteRecordatorios;
                lblEstadoAvisos.Text = preferencia.PermiteRecordatorios
                    ? "Autorización de WhatsApp registrada." : "No autorizaste recordatorios por WhatsApp.";
            }
            catch (SqlException) { MostrarNoDisponible(); }
            catch (ConfigurationErrorsException) { MostrarNoDisponible(); }
        }

        protected void btnGuardarAvisos_Click(object sender, EventArgs e)
        {
            if (!string.Equals(Request.Form[hfTokenAvisos.UniqueID], TokenEsperado, StringComparison.Ordinal))
                throw new HttpException(400, "El formulario ya no es válido. Actualizá la página.");
            try
            {
                string telefono = chkPermitirWhatsApp.Checked
                    ? ReglasPreferenciaWhatsApp.UnirTelefono(ddlPaisWhatsApp.SelectedValue, txtWhatsApp.Text)
                    : string.Empty;
                new PreferenciaWhatsAppDatos().GuardarPropia(UsuarioId, VersionCredenciales, BarberiaId,
                    telefono, chkPermitirWhatsApp.Checked);
                CargarPreferencias();
                if (btnGuardarAvisos.Enabled)
                    lblMensajeAvisos.Text = "Tus preferencias quedaron guardadas.";
            }
            catch (ArgumentException ex) { lblMensajeAvisos.Text = Server.HtmlEncode(ex.Message); }
            catch (UnauthorizedAccessException) { throw new HttpException(403, "La cuenta no puede modificar estas preferencias."); }
            catch (SqlException) { MostrarNoDisponible(); }
            catch (ConfigurationErrorsException) { MostrarNoDisponible(); }
        }

        private void MostrarNoDisponible()
        {
            btnGuardarAvisos.Enabled = false;
            lblMensajeAvisos.Text = "No pudimos consultar tus preferencias. Intentá nuevamente en unos minutos.";
        }
    }
}
