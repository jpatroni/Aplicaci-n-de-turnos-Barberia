using System;
using System.Configuration;
using System.Data.SqlClient;
using Dominio;
using Notificaciones;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class RestablecerContrasena : PaginaRecuperacion
    {
        protected void btnRestablecer_Click(object sender, EventArgs e)
        {
            try
            {
                var servicio = new ServicioRecuperacion(ConfiguracionCorreo.Cargar());
                Guid referencia;
                if (!Guid.TryParseExact(Request.QueryString["solicitud"], "N", out referencia)
                    || !servicio.EsValida(referencia, hfToken.Value, DateTime.UtcNow))
                { MostrarInvalido(); return; }
                string error = ReglasRegistro.ValidarContrasena(txtClave.Text);
                if (error.Length > 0) { lblMensaje.Text = Server.HtmlEncode(error); return; }
                if (txtClave.Text != txtConfirmar.Text)
                { lblMensaje.Text = "Las contraseñas no coinciden. Volvé a escribirlas."; return; }

                bool cambio = servicio.Restablecer(referencia, hfToken.Value,
                    Contrasenas.GenerarHash(txtClave.Text), DateTime.UtcNow);
                if (!cambio) { MostrarInvalido(); return; }
                EnvioInmediato.Iniciar();
                Session.Clear(); Session.Abandon();
                hfToken.Value = ""; pnlClave.Visible = false;
                lblMensaje.Text = "Tu contraseña ya está actualizada. Volvé a ingresar con la nueva contraseña.";
            }
            catch (ConfigurationErrorsException) { lblMensaje.Text = "La recuperación por correo no está disponible en este momento."; }
            catch (SqlException) { lblMensaje.Text = "No pudimos guardar el cambio. Intentá nuevamente en unos minutos."; }
        }
        private void MostrarInvalido()
        {
            pnlClave.Visible = false; hfToken.Value = "";
            lblMensaje.Text = "El enlace venció o ya no está disponible. Solicitá uno nuevo para continuar.";
        }
    }
}
