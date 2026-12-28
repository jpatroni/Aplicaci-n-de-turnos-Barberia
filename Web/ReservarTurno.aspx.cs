using Datos;
using Dominio;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using System.Web;
using System.Web.Services;
using System.Web.Script.Services;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class ReservarTurno : PaginaBarberia
    {

        private Cliente BuscarClienteActivo(int clienteId)
        {
            Cliente cliente = new ClienteDatos()
                .BuscarPorId(clienteId, BarberiaId);

            return cliente != null && cliente.Activo ? cliente : null;
        }

        private bool EsReservaDeRecepcion()
        {
            return Session["PerfilUsuario"] is PerfilUsuario perfil
                && (perfil == PerfilUsuario.Recepcionista || perfil == PerfilUsuario.Administrador);
        }

        // Verifica el perfil en cada solicitud, también al enviar un formulario.
        protected override void OnPreInit(EventArgs e)
        {
            base.OnPreInit(e);
            if (!EsReservaDeRecepcion() && (!(Session["Cliente"] is Cliente cliente) || cliente.Id <= 0
                || !(Session["PerfilUsuario"] is PerfilUsuario perfil)
                || perfil != PerfilUsuario.Cliente))
            {
                GuardarBarberoSolicitado();
                Response.Redirect(NavegacionBarberia.Url(this, "Ingreso"));
                return;
            }

        }

        protected void Page_Load(object sender, EventArgs e)
        {
            pnlClienteRecepcion.Visible = EsReservaDeRecepcion();
            lnkVolver.NavigateUrl = EsReservaDeRecepcion() ? "~/Recepcion.aspx" : NavegacionBarberia.Url(this, "Servicios");
            lnkVolver.Text = EsReservaDeRecepcion() ? "Volver a Recepción" : "Volver a servicios";
            txtFecha.Attributes["min"] = HorarioTurnos.Ahora.Date.ToString("yyyy-MM-dd");
            if (!IsPostBack)
            {
                ReiniciarHorarios();
                EjecutarAccion(PrepararFormulario);
                MostrarConfirmacionPendiente();
            }
        }

        // Los cambios de servicio, barbero o fecha invalidan el horario anterior.
        protected void SeleccionReserva_Changed(object sender, EventArgs e)
        {
            EjecutarAccion(CargarDisponibilidad);
        }

        protected void btnConsultarHorarios_Click(object sender, EventArgs e)
        {
            EjecutarAccion(CargarDisponibilidad);
        }

        protected void btnConfirmarTurno_Click(object sender, EventArgs e)
        {
            Page.Validate("Reserva");
            if (!Page.IsValid)
                return;

            Turno solicitud;
            string error = LeerSolicitud(out solicitud);
            if (!string.IsNullOrEmpty(error))
            {
                MostrarMensaje(error, true);
                return;
            }

            EjecutarAccion(() => ConfirmarReserva(solicitud));
        }

        // Cargar los barberos y servicios en los dropdownlists.
        private void PrepararFormulario()
        {
            if (EsReservaDeRecepcion())
                CargarClientesRecepcion();
            CargarBarberos();
            CargarServicios();
            if (!EsReservaDeRecepcion())
                AplicarPreseleccion();
            AplicarBarberoPreseleccionado();
        }

        // Conserva la elección del Inicio mientras el cliente ingresa a su cuenta.
        private void GuardarBarberoSolicitado()
        {
            int id;
            if (!int.TryParse(Request.QueryString["idBarbero"], out id) || id <= 0) return;
            var barbero = new BarberoDatos().BuscarPorId(id, BarberiaId);
            if (barbero != null && barbero.Activo)
            {
                Session["IdBarbero"] = id;
                Session["BarberiaSeleccionReserva"] = BarberiaId;
            }
        }

        private void AplicarBarberoPreseleccionado()
        {
            string id = Request.QueryString["idBarbero"]
                ?? Convert.ToString(Session["IdBarbero"], CultureInfo.InvariantCulture);
            Session.Remove("IdBarbero");
            ListItem item = ddlBarbero.Items.FindByValue(id);
            if (!string.IsNullOrEmpty(id) && item != null)
                ddlBarbero.SelectedValue = id;
        }

        private void CargarClientesRecepcion()
        {
            lblResultadoClientes.Text = "Escribí para buscar y elegí una sugerencia. Se muestran hasta 10 coincidencias.";
            int id;
            if (!int.TryParse(Request.QueryString["clienteId"], out id))
                return;

            MostrarClienteSeleccionado(BuscarClienteActivo(id));
        }

        private void MostrarClienteSeleccionado(Cliente cliente)
        {
            if (cliente == null || !cliente.Activo)
            {
                hfClienteReservaId.Value = string.Empty;
                txtBuscarClienteReserva.Text = string.Empty;
                lblResultadoClientes.Text = "No se encontró un cliente activo. Buscá y seleccioná otra ficha.";
                return;
            }

            hfClienteReservaId.Value = cliente.Id.ToString(CultureInfo.InvariantCulture);
            txtBuscarClienteReserva.Text = DescribirCliente(cliente);
            lblResultadoClientes.Text = "Cliente seleccionado para el turno.";
        }

        protected void btnSeleccionarClienteReserva_Click(object sender, EventArgs e)
        {
            if (!EsReservaDeRecepcion())
                return;

            ReiniciarHorarios();
            EjecutarAccion(() =>
            {
                var cliente = BuscarClienteActivo(ObtenerClienteReservaId());
                MostrarClienteSeleccionado(cliente);
                if (cliente != null && cliente.Activo)
                    CargarDisponibilidad();
            });
        }

        private static string DescribirCliente(Cliente cliente)
        {
            return cliente.Apellido + ", " + cliente.Nombre + " — " + cliente.Telefono;
        }

        // Esta consulta AJAX exige el mismo perfil que la pantalla de Recepción.
        [WebMethod(EnableSession = true)]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public static object BuscarClientes(string texto)
        {
            var perfil = HttpContext.Current.Session["PerfilUsuario"];
            if (!(perfil is PerfilUsuario)
                || ((PerfilUsuario)perfil != PerfilUsuario.Recepcionista
                    && (PerfilUsuario)perfil != PerfilUsuario.Administrador))
                throw new HttpException(403, "No tenés permiso para buscar clientes.");
            try
            {
                var cuenta = SesionBarberia.Validar(HttpContext.Current);
                if (cuenta == null || !cuenta.BarberiaId.HasValue)
                    throw new HttpException(403, "No se pudo identificar la barbería de tu cuenta.");
                return new ClienteDatos().BuscarSugerencias(texto, cuenta.BarberiaId.Value)
    .Select(c => new { c.Id, Descripcion = DescribirCliente(c) })
    .ToArray();
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("Búsqueda de clientes: {0}", ex);
                throw new HttpException(503, "No pudimos consultar los clientes.");
            }
            catch (ConfigurationErrorsException ex)
            {
                System.Diagnostics.Trace.TraceError("Configuración de clientes: {0}", ex);
                throw new HttpException(503, "No pudimos consultar los clientes.");
            }
        }
        // Un cliente siempre reserva para sí mismo; solo el personal puede elegir otra ficha.
        private int ObtenerClienteReservaId()
        {
            if (!EsReservaDeRecepcion())
                return ((Cliente)Session["Cliente"]).Id;

            int id;
            return int.TryParse(hfClienteReservaId.Value, out id) ? id : 0;
        }

        private void CargarBarberos()
        {
            var lista = new BarberoDatos().ListarPorBarberia(BarberiaId)
                .Where(bar => bar.Activo)
                .Select(bar => new
                {
                    bar.Id,
                    NombreCompleto = bar.Nombre + " " + bar.Apellido
                }).ToList();

            ddlBarbero.DataSource = lista;
            ddlBarbero.DataTextField = "NombreCompleto";
            ddlBarbero.DataValueField = "Id";
            ddlBarbero.DataBind();
            ddlBarbero.Items.Insert(0, new ListItem("Seleccioná un barbero", ""));
        }

        private void CargarServicios()
        {
            // Solo ofrece servicios activos de la barbería de la cuenta.
            ddlServicio.DataSource = new ServicioDatos()
                .ListarPorBarberia(BarberiaId)
                .Where(s => s.Activo)
                .ToList();
            ddlServicio.DataTextField = "Nombre";
            ddlServicio.DataValueField = "Id";
            ddlServicio.DataBind();
            ddlServicio.Items.Insert(0, new ListItem("Seleccioná un servicio", ""));
        }

        // Si hay un servicio seleccionado en la página de servicios, lo seleccionamos.
        private void AplicarPreseleccion()
        {
            if (!(Session["BarberiaSeleccionReserva"] is int barberia) || barberia != BarberiaId)
            {
                Session.Remove("IdServicio");
                return;
            }
            string id = Convert.ToString(Session["IdServicio"], CultureInfo.InvariantCulture);
            // Evitar reutilizar la selección en futuros ingresos, como en el último cambio de Cris.
            Session.Remove("IdServicio");
            ListItem item = ddlServicio.Items.FindByValue(id);
            if (string.IsNullOrEmpty(id) || item == null)
            {
                // Puede pasar si el servicio fue eliminado o dado de baja.
                Session.Remove("IdServicio");
                return;
            }

            ddlServicio.SelectedValue = id;
            // Bloquear la selección del servicio que vino desde el catálogo.
            ddlServicio.Enabled = false;
        }

        // Solo prepara el estado visual; no consulta ni guarda en SQL.
        private void ReiniciarHorarios()
        {
            ddlHorario.Items.Clear();
            ddlHorario.Items.Add(new ListItem("Seleccioná un horario disponible", ""));
            ddlHorario.Enabled = false;
            btnConfirmarTurno.Enabled = false;
        }

        // Lee la selección sin conversiones que lancen errores por campos vacíos.
        private string LeerSeleccion(out int barberoId, out int servicioId, out DateTime fecha)
        {
            barberoId = 0;
            servicioId = 0;
            fecha = DateTime.MinValue;

            if (!int.TryParse(ddlServicio.SelectedValue, out servicioId) || servicioId <= 0)
                return "Seleccioná un servicio.";

            if (!int.TryParse(ddlBarbero.SelectedValue, out barberoId) || barberoId <= 0)
                return "Seleccioná un barbero.";

            if (!DateTime.TryParseExact(txtFecha.Text, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                return "Ingresá una fecha válida.";

            return ReglasTurno.ValidarFecha(fecha, BarberiaActual.Horario);
        }

        // Comprueba que las opciones sigan activas y pertenezcan a la barbería.
        private Servicio ObtenerServicioDisponible(int servicioId, int barberoId)
        {
            Servicio servicio = new ServicioDatos().BuscarPorId(servicioId, BarberiaId);
            Barbero barbero = new BarberoDatos().BuscarPorId(barberoId, BarberiaId);

            if (servicio == null || !servicio.Activo || barbero == null || !barbero.Activo)
                return null;

            return servicio;
        }

        // Consulta disponibilidad real; no genera una lista fija de horarios.
        private void CargarDisponibilidad()
        {
            ReiniciarHorarios();
            int barberoId, servicioId;
            DateTime fecha;
            string error = LeerSeleccion(out barberoId, out servicioId, out fecha);
            if (!string.IsNullOrEmpty(error))
            {
                MostrarMensaje(error);
                return;
            }

            Servicio servicio = ObtenerServicioDisponible(servicioId, barberoId);
            if (servicio == null)
            {
                MostrarMensaje("El servicio o el barbero ya no están disponibles. Volvé a elegir desde Servicios.", true);
                return;
            }

            var horarios = new TurnoDatos().ObtenerHorariosDisponibles(
                barberoId, fecha, servicio.DuracionMinutos, BarberiaId);
            MostrarHorarios(horarios);
        }

        private void MostrarHorarios(System.Collections.Generic.List<DateTime> horarios)
        {
            foreach (DateTime horario in horarios)
            {
                string valor = horario.ToString("HH:mm", CultureInfo.InvariantCulture);
                ddlHorario.Items.Add(new ListItem(valor, valor));
            }

            bool hayHorarios = horarios.Count > 0;
            ddlHorario.Enabled = hayHorarios;
            btnConfirmarTurno.Enabled = hayHorarios;
            MostrarMensaje(hayHorarios
                ? "Elegí uno de los horarios disponibles para confirmar."
                : "No hay horarios disponibles para esa selección. Probá otro día o barbero.");
        }

        // Obtener los datos seleccionados y formar una solicitud de reserva.
        private string LeerSolicitud(out Turno solicitud)
        {
            solicitud = null;
            int clienteId = ObtenerClienteReservaId();
            if (clienteId <= 0)
                return "Seleccioná el cliente al que le estás dando el turno.";
            int barberoId, servicioId;
            DateTime fecha, fechaHora;
            string error = LeerSeleccion(out barberoId, out servicioId, out fecha);
            if (!string.IsNullOrEmpty(error))
                return error;

            string texto = fecha.ToString("yyyy-MM-dd") + " " + ddlHorario.SelectedValue;
            if (!DateTime.TryParseExact(texto, "yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaHora))
                return "Seleccioná un horario disponible.";

            if (fechaHora <= HorarioTurnos.Ahora)
                return "Ese horario ya pasó. Consultá nuevamente la disponibilidad.";

            solicitud = new Turno
            {
                Cliente = new Cliente { Id = clienteId },
                Barbero = new Barbero { Id = barberoId },
                Servicio = new Servicio { Id = servicioId },
                FechaHora = fechaHora
            };
            return string.Empty;
        }

        // Guardar el turno: Datos vuelve a comprobar el horario dentro de su transacción.
        private void ConfirmarReserva(Turno solicitud)
        {
            if (BuscarClienteActivo(solicitud.Cliente.Id) == null)
            {
                ReiniciarHorarios();
                MostrarClienteSeleccionado(null);
                MostrarMensaje(
                    "El cliente no está activo o no pertenece a esta barbería.",
                    true);
                return;
            }

            if (ObtenerServicioDisponible(
                solicitud.Servicio.Id, solicitud.Barbero.Id) == null)
            {
                ReiniciarHorarios();
                MostrarMensaje(
                    "El servicio o el barbero no están disponibles en esta barbería.",
                    true);
                return;
            }

            bool guardado = new TurnoDatos().GuardarTurno(
                solicitud.Cliente.Id, solicitud.Barbero.Id,
                solicitud.Servicio.Id, solicitud.FechaHora, BarberiaId);

            if (!guardado)
            {
                CargarDisponibilidad();
                MostrarMensaje("No se pudo reservar: el horario o alguna de las opciones ya no están disponibles. Revisá la selección y elegí otro horario.", true);
                return;
            }

            // Redirige a un GET para que actualizar el navegador no repita el envío.
            Session["FechaReservaConfirmada"] = solicitud.FechaHora;
            Session.Remove("IdServicio");
            Response.Redirect(NavegacionBarberia.Url(this, EsReservaDeRecepcion() ? "Reserva" : "Cuenta"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void MostrarConfirmacionPendiente()
        {
            if (!(Session["FechaReservaConfirmada"] is DateTime fecha))
                return;

            Session.Remove("FechaReservaConfirmada");
            MostrarMensaje("¡Turno confirmado para el " + fecha.ToString("dd/MM/yyyy")
                + " a las " + fecha.ToString("HH:mm") + "!");
        }

        // Maneja errores técnicos, sin usarlos para validar campos del formulario.
        private void EjecutarAccion(Action accion)
        {
            try
            {
                accion();
            }
            catch (SqlException ex)
            {
                Trace.Warn("Reserva", "Falló una operación de turnos.", ex);
                ReiniciarHorarios();
                MostrarMensaje("No pudimos completar la operación con la base. Verificá el turno con Recepción antes de volver a confirmar.", true);
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("Reserva", "Falta configurar BarberiaDB.", ex);
                ReiniciarHorarios();
                MostrarMensaje("No se pudo conectar con la base. Revisá la configuración BarberiaDB.", true);
            }
            catch (ArgumentException ex)
            {
                Trace.Warn("Reserva", "Selección no válida.", ex);
                ReiniciarHorarios();
                MostrarMensaje("La selección no es válida. Volvé a consultar los horarios.", true);
            }
        }

        private void MostrarMensaje(string mensaje, bool esError = false)
        {
            lblMensaje.Text = Server.HtmlEncode(mensaje);
            lblMensaje.CssClass = esError
                ? "reservar-mensaje reservar-error"
                : "reservar-mensaje";
        }
    }
}
