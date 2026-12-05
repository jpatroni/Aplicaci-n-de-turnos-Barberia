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
        protected override void OnPreInit(EventArgs e)
        {
            if (!(Session["PerfilUsuario"] is PerfilUsuario perfil))
            {
                Response.Redirect("~/Ingresar.aspx");
                return;
            }
            if (perfil != PerfilUsuario.Recepcionista && perfil != PerfilUsuario.Administrador)
                throw new HttpException(403, "No tenés permiso para crear fichas de clientes.");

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
                MostrarError(ex.Number == 51001 || ex.Number == 2601 || ex.Number == 2627
                    ? "Ese correo ya tiene una cuenta. Volvé a Recepción y buscá al cliente en el listado."
                    : "No pudimos crear la cuenta. Revisá el listado antes de volver a intentarlo.");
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
            return new RegistroDatos().RegistrarCliente(cliente, hash);
        }

        private void MostrarError(string mensaje)
        {
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }
    }
}
