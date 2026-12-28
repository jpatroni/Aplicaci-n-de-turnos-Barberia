using Aplicación_de_turnos_Barberia.Seguridad;
using Datos;
using Dominio;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;

namespace Aplicación_de_turnos_Barberia
{
    public partial class Ingresar : System.Web.UI.Page
    {
        private Barberia _barberiaIngreso;

        protected override void OnPreInit(EventArgs e)
        {
            string slug = Convert.ToString(RouteData.Values["barberia"], CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(slug))
            {
                try { _barberiaIngreso = new BarberiaDatos().BuscarPublicaPorSlug(slug); }
                catch (SqlException) { throw new HttpException(503, "No pudimos consultar la barbería."); }
                catch (ConfigurationErrorsException) { throw new HttpException(503, "No pudimos consultar la barbería."); }
                if (_barberiaIngreso == null) throw new HttpException(404, "El enlace de la barbería no está disponible.");
                NavegacionBarberia.Establecer(this, _barberiaIngreso);
            }
            string token = Session["TokenFormularioIngreso"] as string;
            if (string.IsNullOrEmpty(token))
            {
                token = Guid.NewGuid().ToString("N");
                Session["TokenFormularioIngreso"] = token;
            }
            ViewStateUserKey = token + ":" + (_barberiaIngreso == null ? "global" : _barberiaIngreso.Slug);
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            base.OnPreInit(e);
        }

        protected void btnIngresar_Click(object sender, EventArgs e)
        {
            lblErrorIngreso.Text = string.Empty;
            if (!ReglasRegistro.EsEmailValido(txtEmail.Text.Trim())
                || string.IsNullOrEmpty(txtPassword.Text))
            {
                lblErrorIngreso.Text = "Ingresá un correo válido y tu contraseña.";
                return;
            }

            IntentarIngresar();
        }

        private void IntentarIngresar()
        {
            try
            {
                Autenticar();
            }
            catch (SqlException ex)
            {
                Trace.Warn("Ingreso", "Falló la consulta de la cuenta.", ex);
                lblErrorIngreso.Text = "No pudimos verificar la cuenta. Intentá nuevamente.";
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("Ingreso", "Falta configurar BarberiaDB.", ex);
                lblErrorIngreso.Text = "No se pudo conectar con la base. Revisá la configuración BarberiaDB.";
            }
        }

        private void Autenticar()
        {
            Usuario usuario = new UsuarioDatos().BuscarPorEmail(txtEmail.Text.Trim());

            // Si no existe la cuenta o la contraseña no coincide, frenamos.
            if (usuario == null || !Contrasenas.Verificar(txtPassword.Text, usuario.PasswordHash)
                || (usuario.Perfil == PerfilUsuario.Cliente && usuario.Cliente == null)
                || (_barberiaIngreso != null && usuario.BarberiaId != _barberiaIngreso.Id))
            {
                lblErrorIngreso.Text = "El correo o la contraseña no son correctos.";
                return;
            }

            CrearSesion(usuario);
            Response.Redirect(ObtenerDestino(usuario.Perfil), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // Evita conservar un cliente de un ingreso anterior con otro perfil.
        private void CrearSesion(Usuario usuario)
        {
            Session.Remove("Cliente");
            Session.Remove("ClienteId");
            Session.Remove("FechaReservaConfirmada");
            Session["UsuarioId"] = usuario.Id;
            Session["VersionCredenciales"] = usuario.VersionCredenciales;
            Session["PerfilUsuario"] = usuario.Perfil;
            Session["BarberiaId"] = usuario.BarberiaId;
            if (!(Session["BarberiaSeleccionReserva"] is int seleccionada) || seleccionada != usuario.BarberiaId)
            {
                Session.Remove("IdServicio");
                Session.Remove("IdBarbero");
                Session.Remove("BarberiaSeleccionReserva");
            }
            if (usuario.BarberiaId is int barberiaId)
            {
                var local = new BarberiaDatos().BuscarActivaPorId(barberiaId);
                if (local != null) NavegacionBarberia.Establecer(this, local);
            }
            if (usuario.Perfil != PerfilUsuario.Cliente)
                Session.Remove("IdBarbero");

            if (usuario.Perfil == PerfilUsuario.Cliente)
            {
                Session["Cliente"] = usuario.Cliente;
                Session["ClienteId"] = usuario.Cliente.Id;
            }
        }

        private string ObtenerDestino(PerfilUsuario perfil)
        {
            if (perfil == PerfilUsuario.TotalManager)
                return "~/TotalManager.aspx";
            // Recepción entra directo a su pantalla de trabajo.
            if (perfil == PerfilUsuario.Recepcionista)
                return "~/Recepcion.aspx";

            if (perfil == PerfilUsuario.Administrador)
                return "~/Administracion.aspx";

            return Session["IdServicio"] != null || Session["IdBarbero"] != null
                ? NavegacionBarberia.Url(this, "Reserva") : NavegacionBarberia.Url(this, "Cuenta");
        }

        protected void btnVolver_Click(object sender, EventArgs e)
        {
            Response.Redirect(NavegacionBarberia.Url(this, "Inicio"), false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
