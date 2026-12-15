using System;
using System.Collections.Generic;
using System.Web.UI;
using Datos;
using Dominio;
using System.IO;
using System.Web;
using System.Configuration;
using System.Data.SqlClient;
using Aplicación_de_turnos_Barberia.Archivos;

namespace Aplicación_de_turnos_Barberia
{
    public partial class GestionBarberos : Seguridad.PaginaAdministracion
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                MostrarListado();
            }
        }

        // Muestra los barberos registrados de DB
        private void CargarBarberos()
        {
            BarberoDatos datos = new BarberoDatos();

            dgvBarberos.DataSource = datos.ListarPorBarberia(BarberiaId);
            dgvBarberos.DataBind();
        }

        
        private void MostrarListado()
        {
            pnlListado.Visible = true;
            pnlFormulario.Visible = false;

            LimpiarCampos();
            CargarBarberos();
        }

        // Abre el form para registrar un barbero
        protected void btnNuevo_Click(object sender, EventArgs e)
        {
            LimpiarCampos();

            lblTituloFormulario.Text = "Alta de Barbero";

            btnAlta.Visible = true;
            btnModificacion.Visible = false;
            btnBaja.Visible = false;
            btnReactivar.Visible = false;

            pnlListado.Visible = false;
            pnlFormulario.Visible = true;
        }

        // Selecciona un barbero para modificarlo
        protected void dgvBarberos_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            int id = Convert.ToInt32(
                dgvBarberos.SelectedDataKey.Value);

            BarberoDatos datos = new BarberoDatos();
            Barbero barbero = datos.BuscarPorId(id, BarberiaId);

            if (barbero == null)
            {
                MostrarMensaje("No se encontró el barbero.");
                return;
            }

            // Carga los datos en el form
            hfIdBarbero.Value = barbero.Id.ToString();
            txtNombre.Text = barbero.Nombre;
            txtApellido.Text = barbero.Apellido;
            txtEspecialidad.Text = barbero.Especialidad;
            txtDescripcion.Text = barbero.Descripcion;
            imgFotoActual.ImageUrl = ObtenerFotoListado(barbero.FotoUrl);

            lblTituloFormulario.Text = "Modificación de Barbero";

            btnAlta.Visible = false;
            btnModificacion.Visible = true;
            btnBaja.Visible = barbero.Activo;
            btnReactivar.Visible = !barbero.Activo;
            pnlListado.Visible = false;
            pnlFormulario.Visible = true;
        }

        protected void btnAlta_Click(object sender, EventArgs e) { GuardarCambios(0); }

        protected void btnModificacion_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hfIdBarbero.Value, out id) || id <= 0)
            {
                MostrarMensaje("Primero seleccioná un barbero.");
                return;
            }
            GuardarCambios(id);
        }

        // BAJA: desactiva un barbero sin eliminarlo de DB
        protected void btnBaja_Click(object sender, EventArgs e)
        {
            int id;

            if (!int.TryParse(hfIdBarbero.Value, out id))
            {
                MostrarMensaje("Primero seleccioná un barbero.");
                return;
            }

            BarberoDatos datos = new BarberoDatos();

            if (datos.Baja(id, BarberiaId))
            {
                MostrarListado();
                MostrarMensaje("Barbero dado de baja correctamente.");
            }
            else
            {
                MostrarMensaje(
                    "El barbero no existe o ya está inactivo.");
            }
        }
        // ALTA LÓGICA: reactiva un barbero dado de baja
        protected void btnReactivar_Click(object sender, EventArgs e)
        {
            int id;

            if (!int.TryParse(hfIdBarbero.Value, out id))
            {
                MostrarMensaje("Primero seleccioná un barbero.");
                return;
            }

            BarberoDatos datos = new BarberoDatos();

            if (datos.Reactivar(id, BarberiaId))
            {
                MostrarListado();
                MostrarMensaje("Barbero dado de alta correctamente.");
            }
            else
            {
                MostrarMensaje("El barbero no existe o ya está activo.");
            }
        }
        // Comprueba si otro barbero esta duplicado nombre +apellido
        private bool ExisteDuplicado(
            string nombre, string apellido, int idActual)
        {
            BarberoDatos datos = new BarberoDatos();
            List<Barbero> barberos = datos.ListarPorBarberia(BarberiaId);

            foreach (Barbero barbero in barberos)
            {
                if (barbero.Id != idActual &&
                    string.Equals(barbero.Nombre.Trim(),
                        nombre.Trim(),
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(barbero.Apellido.Trim(),
                        apellido.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        
        // La foto vigente se obtiene de la fila propia, nunca del formulario.
        private void GuardarCambios(int id)
        {
            if (!ValidarCampos()) return;
            try
            {
                var datos = new BarberoDatos();
                Barbero actual = id == 0 ? null : datos.BuscarPorId(id, BarberiaId);
                if (id != 0 && actual == null)
                {
                    MostrarMensaje("No se encontró el barbero.");
                    return;
                }
                Barbero barbero = LeerTextos(id);
                if (ExisteDuplicado(barbero.Nombre, barbero.Apellido, id))
                {
                    MostrarMensaje("Ya existe otro barbero con ese nombre y apellido.");
                    return;
                }
                using (FotoNueva foto = CrearFotoNueva())
                {
                    barbero.FotoUrl = foto == null ? (actual == null ? "" : actual.FotoUrl) : foto.RutaVirtual;
                    bool guardado = id == 0 ? datos.Alta(barbero) : datos.Modificacion(barbero);
                    if (!guardado)
                    {
                        MostrarMensaje("No se pudo guardar el barbero. Actualizá el listado.");
                        return;
                    }
                    if (foto != null) foto.Confirmar();
                }
                MostrarListado();
                MostrarMensaje(id == 0 ? "Barbero registrado correctamente." : "Barbero modificado correctamente.");
            }
            catch (ArgumentException ex) { MostrarMensaje(ex.Message); }
            catch (IOException ex) { MostrarErrorGuardado(ex); }
            catch (UnauthorizedAccessException ex) { MostrarErrorGuardado(ex); }
            catch (SqlException ex) { MostrarErrorGuardado(ex); }
            catch (ConfigurationErrorsException ex) { MostrarErrorGuardado(ex); }
        }

        private void MostrarErrorGuardado(Exception error)
        {
            Trace.Warn("Barbero", "No se pudo guardar el barbero o su foto.", error);
            MostrarMensaje("No se pudieron guardar los cambios. Intentá nuevamente.");
        }

        private Barbero LeerTextos(int id)
        {
            return new Barbero
            {
                Id = id, BarberiaId = BarberiaId,
                Nombre = txtNombre.Text.Trim(), Apellido = txtApellido.Text.Trim(),
                Especialidad = txtEspecialidad.Text.Trim(), Descripcion = txtDescripcion.Text.Trim()
            };
        }

        private bool ValidarCampos()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) ||
                string.IsNullOrWhiteSpace(txtApellido.Text))
            {
                MostrarMensaje("Ingresá el nombre y apellido.");
                return false;
            }

            return true;
        }

        // Limpia los campos del form
        private void LimpiarCampos()
        {
            hfIdBarbero.Value = "";
            txtNombre.Text = "";
            txtApellido.Text = "";
            txtEspecialidad.Text = "";
            txtDescripcion.Text = "";
            imgFotoActual.ImageUrl = ResolveUrl("~/Imagenes/Barberos/sin-foto.png");
            imgFotoActual.Visible = true;
            dgvBarberos.SelectedIndex = -1;
        }

      
        protected void btnVolver_Click(object sender, EventArgs e)
        {
            MostrarListado();
        }

        
        private void MostrarMensaje(string mensaje)
        {
            lblMensaje.Text = Server.HtmlEncode(mensaje);
            lblMensaje.CssClass =
                "d-block alert alert-info mb-3";
        }

        private FotoNueva CrearFotoNueva()
        {
            if (!fuFoto.HasFile) return null;
            var almacen = new AlmacenFotosBarberos(Server.MapPath("~/Imagenes/Barberos/"));
            return almacen.Guardar(fuFoto.PostedFile.InputStream, fuFoto.PostedFile.ContentLength,
                fuFoto.FileName, BarberiaId);
        }

        protected string ObtenerFotoListado(object fotoUrl)
        {
            return ResolveUrl(AlmacenFotosBarberos.RutaParaMostrar(Convert.ToString(fotoUrl),
                BarberiaId, ruta => File.Exists(Server.MapPath(ruta))));
        }
    }
}
