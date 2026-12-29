using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using Datos;
using Dominio;
using Notificaciones;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class RecuperarContrasena : PaginaRecuperacion
    {
        private Barberia local;
        protected string UrlIngreso { get { return local == null ? ResolveUrl("~/Ingresar.aspx")
            : GetRouteUrl("IngresoBarberia", new { barberia = local.Slug }); } }

        protected override void OnPreInit(EventArgs e)
        {
            string slug = Convert.ToString(RouteData.Values["barberia"]);
            if (!string.IsNullOrEmpty(slug))
            {
                try { local = new BarberiaDatos().BuscarPublicaPorSlug(slug); }
                catch (SqlException) { throw new HttpException(503, "No pudimos consultar la barbería."); }
                catch (ConfigurationErrorsException) { throw new HttpException(503, "No pudimos consultar la barbería."); }
                if (local == null) throw new HttpException(404, "El enlace no está disponible.");
            }
            base.OnPreInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!ConfiguracionCorreo.EstaConfigurado())
            {
                btnSolicitar.Enabled = false;
                lblMensaje.Text = "La recuperación por correo todavía no está disponible. Contactá a la administración de tu barbería.";
            }
        }

        protected void btnSolicitar_Click(object sender, EventArgs e)
        {
            if (!ReglasRegistro.EsEmailValido(txtEmail.Text.Trim()))
            { lblMensaje.Text = "Ingresá un correo electrónico válido."; return; }
            try
            {
                new ServicioRecuperacion(ConfiguracionCorreo.Cargar()).Solicitar(txtEmail.Text.Trim(),
                    local == null ? (int?)null : local.Id, Request.UserHostAddress ?? "desconocido", DateTime.UtcNow);
                EnvioInmediato.Iniciar();
                lblMensaje.Text = "Si el correo corresponde a una cuenta habilitada, recibirás un enlace. Revisá también el correo no deseado. Podés volver a solicitarlo en unos minutos.";
            }
            catch (ConfigurationErrorsException) { lblMensaje.Text = "La recuperación por correo todavía no está disponible."; }
            catch (SqlException) { lblMensaje.Text = "No pudimos recibir la solicitud. Intentá nuevamente en unos minutos."; }
        }
    }
}
