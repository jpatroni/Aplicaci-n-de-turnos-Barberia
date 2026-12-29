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
    public partial class RegistrateForm : System.Web.UI.Page
    {
        private Barberia _barberiaRegistro;

        protected string NombreBarberiaRegistro
        {
            get { return Server.HtmlEncode(_barberiaRegistro.Nombre); }
        }

        protected override void OnPreInit(EventArgs e)
        {
            if (Session["PerfilUsuario"] != null)
                throw new HttpException(403, "Cerrá tu sesión para crear otra cuenta. El personal puede dar de alta clientes desde Recepción.");

            // No acepta BarberiaId desde campos, query strings ni una sesion anterior.
            string slug = Convert.ToString(RouteData.Values["barberia"], CultureInfo.InvariantCulture);
            try
            {
                _barberiaRegistro = new BarberiaDatos().BuscarPublicaPorSlug(slug);
            }
            catch (SqlException ex)
            {
                Trace.Warn("Registro", "No se pudo identificar el local del enlace.", ex);
                throw new HttpException(503, "No pudimos consultar la barbería. Intentá nuevamente.");
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("Registro", "No se pudo consultar la configuración del local.", ex);
                throw new HttpException(503, "No pudimos consultar la barbería. Intentá nuevamente.");
            }

            if (_barberiaRegistro == null)
                throw new HttpException(404, "Para crear tu cuenta, abrí el enlace de registro de tu barbería.");

            NavegacionBarberia.Establecer(this, _barberiaRegistro);
            NavegacionBarberia.RecordarEnlace(this, _barberiaRegistro);

            // Una sesion anonima vacia puede cambiar de identificador entre GET y POST.
            // Persistir el token conserva la sesion y vincula el formulario con su local.
            string tokenFormulario = Session["TokenRegistroPublico"] as string;
            if (string.IsNullOrEmpty(tokenFormulario))
            {
                tokenFormulario = Guid.NewGuid().ToString("N");
                Session["TokenRegistroPublico"] = tokenFormulario;
            }
            ViewStateUserKey = tokenFormulario + ":" + _barberiaRegistro.Slug;
            base.OnPreInit(e);
        }

        protected void btnRegistrar_Click(object sender, EventArgs e)
        {
            lblErrorRegistro.Text = string.Empty;
            Page.Validate("Registro");
            if (!Page.IsValid)
                return;

            Cliente cliente = LeerCliente();
            string error = ValidarFormulario(cliente);
            if (!string.IsNullOrEmpty(error))
            {
                MostrarError(error);
                return;
            }

            IntentarRegistrar(cliente);
        }

        private Cliente LeerCliente()
        {
            return new Cliente
            {
                Nombre = txtNombre.Text.Trim(),
                Apellido = txtApellido.Text.Trim(),
                Telefono = txtTelefono.Text.Trim(),
                Email = txtEmail.Text.Trim()
            };
        }

        private string ValidarFormulario(Cliente cliente)
        {
            string error = ReglasRegistro.ValidarCliente(cliente);
            return !string.IsNullOrEmpty(error)
                ? error
                : ReglasRegistro.ValidarContrasena(txtPassword.Text);
        }

        // Maneja errores técnicos y conserva el formulario para corregirlo.
        private void IntentarRegistrar(Cliente cliente)
        {
            try
            {
                GuardarRegistro(cliente);
            }
            catch (SqlException ex)
            {
                Trace.Warn("Registro", "Falló el registro de la cuenta.", ex);
                MostrarError("No pudimos completar el registro con esos datos. Revisalos o consultá a tu barbería.");
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("Registro", "Falta configurar BarberiaDB.", ex);
                MostrarError("No se pudo conectar con la base. Revisá la configuración BarberiaDB.");
            }
            catch (ArgumentException ex)
            {
                Trace.Warn("Registro", "Datos de registro no válidos.", ex);
                MostrarError("Revisá los datos y la contraseña antes de volver a registrar.");
            }
        }

        private void GuardarRegistro(Cliente cliente)
        {
            //// Prepara el hash antes de guardar la cuenta.
            string passwordHash = Contrasenas.GenerarHash(txtPassword.Text);

            // Registrar ficha y cuenta de usuario.
            new RegistroDatos().RegistrarCliente(cliente, passwordHash, _barberiaRegistro.Id);

            // Limpiar los campos.
            LimpiarCampos();
            Response.Redirect(NavegacionBarberia.Url(this, "RegistroExitoso"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void LimpiarCampos()
        {
            txtNombre.Text = string.Empty;
            txtApellido.Text = string.Empty;
            txtTelefono.Text = string.Empty;
            txtEmail.Text = string.Empty;
            txtPassword.Text = string.Empty;
        }

        private void MostrarError(string mensaje)
        {
            lblErrorRegistro.Text = Server.HtmlEncode(mensaje);
        }

        protected void btnCancelar_Click(object sender, EventArgs e)
        {
            Response.Redirect(NavegacionBarberia.Url(this, "Inicio"), false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
