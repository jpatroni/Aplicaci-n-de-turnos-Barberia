using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using Datos;
using Dominio;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class NuevoCliente : System.Web.UI.Page
    {
        private int BarberiaId
        {
            get { return (int)Session["BarberiaId"]; }
        }

        protected override void OnPreInit(EventArgs e)
        {
            if (!(Session["PerfilUsuario"] is PerfilUsuario perfil))
            {
                Response.Redirect("~/Ingresar.aspx");
                return;
            }
            if (perfil != PerfilUsuario.Recepcionista && perfil != PerfilUsuario.Administrador)
                throw new HttpException(403, "No tenés permiso para crear fichas de clientes.");

            if (!(Session["BarberiaId"] is int barberiaId) || barberiaId <= 0)
                throw new HttpException(403, "No se pudo identificar la barbería de tu cuenta.");

            ViewStateUserKey = Session.SessionID + ":" + barberiaId;
            base.OnPreInit(e);
        }

        protected void btnGuardarCliente_Click(object sender, EventArgs e)
        {
            lblMensaje.Text = string.Empty;
            Page.Validate("NuevaFicha");
            if (!Page.IsValid)
                return;

            Cliente cliente = LeerFormulario();
            string error = ValidarFormulario(cliente);
            if (!string.IsNullOrEmpty(error))
            {
                MostrarError(error);
                return;
            }
            IntentarCrearCuenta(cliente);
        }

        private string ValidarFormulario(Cliente cliente)
        {
            string error = ReglasRegistro.ValidarCliente(cliente);
            if (!string.IsNullOrEmpty(error))
                return error;

            error = ReglasRegistro.ValidarContrasena(txtPassword.Text);
            if (!string.IsNullOrEmpty(error))
                return error;

            return string.Equals(txtPassword.Text, txtConfirmarPassword.Text, StringComparison.Ordinal)
                ? string.Empty : "Las contraseñas no coinciden.";
        }

        private Cliente LeerFormulario()
        {
            return new Cliente
            {
                Nombre = txtNombre.Text.Trim(),
                Apellido = txtApellido.Text.Trim(),
                Telefono = txtTelefono.Text.Trim(),
                Email = txtEmail.Text.Trim()
            };
        }

        // Reutiliza el registro: ficha y cuenta se guardan juntas o se revierte toda la operación.
        private void IntentarCrearCuenta(Cliente cliente)
        {
            try
            {
                int id = CrearClienteConCuenta(cliente);
                Response.Redirect("~/ReservarTurno.aspx?clienteId=" + id, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (SqlException ex)
            {
                Trace.Warn("NuevoCliente", "No se pudo crear la ficha y la cuenta.", ex);
                MostrarError("No pudimos crear la cuenta con esos datos. Revisá el listado de esta barbería o consultá a Administración.");
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("NuevoCliente", "Falta configurar BarberiaDB.", ex);
                MostrarError("No se pudo conectar con la base de datos.");
            }
            catch (ArgumentException ex)
            {
                MostrarError(ex.Message);
            }
        }

        private int CrearClienteConCuenta(Cliente cliente)
        {
            string hash = Contrasenas.GenerarHash(txtPassword.Text);
            return new RegistroDatos().RegistrarCliente(cliente, hash, BarberiaId);
        }

        private void MostrarError(string mensaje)
        {
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }
    }
}
