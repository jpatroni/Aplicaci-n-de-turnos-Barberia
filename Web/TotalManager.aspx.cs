using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;
using Datos;
using Dominio;
using Notificaciones;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class TotalManager : PaginaTotalManager
    {
        protected bool CorreoDisponible { get { return ConfiguracionCorreo.EstaConfigurado(); } }

        protected void rptCuentasEquipo_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "Restablecer") return;
            string[] ids = Convert.ToString(e.CommandArgument).Split(':');
            int local, usuario;
            if (ids.Length != 2 || !int.TryParse(ids[0], out local) || !int.TryParse(ids[1], out usuario))
                throw new HttpException(403, "La cuenta no está disponible.");
            Ejecutar(() =>
            {
                new ServicioRecuperacion(ConfiguracionCorreo.Cargar()).SolicitarDesdeTotalManager(
                    TotalManagerId, local, usuario, Request.UserHostAddress ?? "desconocido", DateTime.UtcNow);
                EnvioInmediato.Iniciar();
                MostrarMensaje("Si la cuenta sigue habilitada, recibirá un enlace para elegir su contraseña. El envío puede demorar unos minutos.");
            });
        }
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            Ejecutar(CargarLocales);
            string slug = Session["AltaBarberiaCreada"] as string;
            Session.Remove("AltaBarberiaCreada");
            if (!string.IsNullOrEmpty(slug))
            {
                MostrarMensaje("La barbería y sus accesos ya están creados.");
            }
        }

        private void CargarLocales()
        {
            var locales = new GestionBarberiasDatos().ListarDetalles(TotalManagerId);
            rptLocales.DataSource = locales;
            rptLocales.DataBind();
            pnlVacio.Visible = locales.Count == 0;
            lblRecuento.Text = locales.Count.ToString(CultureInfo.InvariantCulture);
        }

        protected void btnCrear_Click(object sender, EventArgs e)
        {
            Ejecutar(() =>
            {
                ValidarClaves();
                var alta = new AltaBarberia
                {
                    Nombre = txtNombre.Text.Trim(), Slug = txtSlug.Text.Trim().ToLowerInvariant(),
                    EmailAdministracion = txtEmailAdmin.Text.Trim(),
                    HashAdministracion = Contrasenas.GenerarHash(txtClaveAdmin.Text)
                };
                if (txtEmailRecepcion.Text.Length > 0 || txtClaveRecepcion.Text.Length > 0 || txtConfirmarRecepcion.Text.Length > 0)
                {
                    alta.EmailRecepcion = txtEmailRecepcion.Text.Trim();
                    alta.HashRecepcion = Contrasenas.GenerarHash(txtClaveRecepcion.Text);
                }
                new GestionBarberiasDatos().Crear(TotalManagerId, alta);
                Session["AltaBarberiaCreada"] = alta.Slug;
                Response.Redirect("~/TotalManager.aspx");
            });
        }

        private void ValidarClaves()
        {
            ValidarClave(txtClaveAdmin.Text, txtConfirmarAdmin.Text, "Administración");
            if (txtEmailRecepcion.Text.Length > 0 || txtClaveRecepcion.Text.Length > 0 || txtConfirmarRecepcion.Text.Length > 0)
                ValidarClave(txtClaveRecepcion.Text, txtConfirmarRecepcion.Text, "Recepción");
        }

        private static void ValidarClave(string clave, string confirmacion, string cuenta)
        {
            string error = ReglasRegistro.ValidarContrasena(clave);
            if (error.Length > 0) throw new ArgumentException(cuenta + ": " + error);
            if (clave != confirmacion) throw new ArgumentException("Las contraseñas de " + cuenta + " no coinciden.");
        }

        protected void rptLocales_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int id;
            if ((e.CommandName != "Pausar" && e.CommandName != "Reactivar")
                || !int.TryParse(Convert.ToString(e.CommandArgument), out id) || id <= 0) return;
            Ejecutar(() =>
            {
                bool cambio = new GestionBarberiasDatos().CambiarEstado(TotalManagerId, id, e.CommandName == "Reactivar");
                CargarLocales();
                MostrarMensaje(cambio ? "Se actualizó el estado del local." : "El local ya tenía ese estado o no está disponible.");
            });
        }

        protected string UrlLocal(object slug)
        {
            return GetRouteUrl("InicioBarberia", new { barberia = Convert.ToString(slug) });
        }

        protected string NombrePerfil(object perfil)
        {
            return (PerfilUsuario)perfil == PerfilUsuario.Administrador ? "Administración" : "Recepción";
        }

        protected void btnSalir_Click(object sender, EventArgs e)
        {
            Session.Clear(); Session.Abandon(); Response.Redirect("~/Ingresar.aspx");
        }

        private void Ejecutar(Action accion)
        {
            try { accion(); }
            catch (UnauthorizedAccessException) { throw new HttpException(403, "Esta operación es exclusiva de TotalManager."); }
            catch (ArgumentException ex) { MostrarMensaje(ex.Message); }
            catch (SqlException ex) { MostrarError(ex); }
            catch (ConfigurationErrorsException ex) { MostrarError(ex); }
        }

        private void MostrarError(Exception ex)
        {
            Trace.Warn("TotalManager", "No se pudo completar la operación.", ex);
            MostrarMensaje("No pudimos completar la operación. Intentá nuevamente.");
        }

        private void MostrarMensaje(string mensaje) { lblMensaje.Text = Server.HtmlEncode(mensaje); }
    }
}
