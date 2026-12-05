using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia
{
    public partial class MiCuenta : System.Web.UI.Page
    {
        private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");
        private int ClienteId { get { return ((Cliente)Session["Cliente"]).Id; } }

        protected override void OnPreInit(EventArgs e)
        {
            if (!(Session["PerfilUsuario"] is PerfilUsuario perfil))
            {
                Response.Redirect("~/Ingresar.aspx");
                return;
            }
            if (perfil != PerfilUsuario.Cliente)
                throw new HttpException(403, "Esta pantalla es para clientes.");
            if (!(Session["Cliente"] is Cliente cliente) || cliente.Id <= 0)
            {
                Response.Redirect("~/Ingresar.aspx");
                return;
            }
            base.OnPreInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            if (!IsPostBack)
            {
                IntentarCargarCuenta();
                MostrarConfirmacion();
            }
        }

        private void IntentarCargarCuenta()
        {
            lblError.Text = string.Empty;
            pnlCuenta.Visible = false;
            try
            {
                CargarCuenta();
            }
            catch (SqlException ex)
            {
                Trace.Warn("MiCuenta", "Falló una consulta de la cuenta.", ex);
                lblError.Text = "No pudimos cargar tu cuenta. Intentá actualizar la página en unos instantes.";
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("MiCuenta", "Falta configurar BarberiaDB.", ex);
                lblError.Text = "No pudimos conectar con la base de datos.";
            }
        }

        private void CargarCuenta()
        {
            Cliente cliente = new ClienteDatos().BuscarPorId(ClienteId);
            if (cliente == null || !cliente.Activo)
            {
                lblError.Text = "Tu ficha no está disponible. Comunicate con Recepción.";
                return;
            }
            lblNombre.Text = Server.HtmlEncode(cliente.Nombre);
            MostrarTurnos(new TurnoDatos().ListarPorCliente(cliente.Id));
            MostrarServicios();
            pnlCuenta.Visible = true;
        }

        private void MostrarTurnos(List<Turno> turnos)
        {
            DateTime ahora = DateTime.Now;
            var proximos = turnos.Where(t => ReglasTurno.EsProximo(t, ahora)).OrderBy(t => t.FechaHora).ToList();
            var historial = turnos.Where(t => !ReglasTurno.EsProximo(t, ahora)).OrderByDescending(t => t.FechaHora).ToList();
            lblActivos.Text = proximos.Count.ToString(Cultura);
            lblVisitas.Text = turnos.Count(t => t.Estado == EstadoTurno.Atendido).ToString(Cultura);
            rptProximos.DataSource = proximos.Select(PrepararTurno).ToList();
            rptProximos.DataBind();
            rptHistorial.DataSource = historial.Select(PrepararTurno).ToList();
            rptHistorial.DataBind();
            pnlSinProximos.Visible = proximos.Count == 0;
            pnlSinHistorial.Visible = historial.Count == 0;
            pnlTablaHistorial.Visible = historial.Count > 0;
            ActualizarVista();
        }

        private object PrepararTurno(Turno turno)
        {
            return new {
                turno.Id, Servicio = turno.Servicio.Nombre,
                Barbero = turno.Barbero.Nombre + " " + turno.Barbero.Apellido,
                FotoBarbero = ObtenerFotoBarbero(turno.Barbero.FotoUrl),
                Fecha = turno.FechaHora.ToString("dddd d 'de' MMMM 'de' yyyy", Cultura),
                Hora = turno.FechaHora.ToString("HH:mm", Cultura),
                Duracion = turno.Servicio.DuracionMinutos,
                Estado = turno.Estado == EstadoTurno.NoAsistio ? "No asistió" : turno.Estado.ToString(),
                EstadoClase = turno.Estado == EstadoTurno.Cancelado ? "cuenta-estado cuenta-cancelado" : "cuenta-estado",
                ServicioId = turno.Servicio.Id, ServicioActivo = turno.Servicio.Activo
            };
        }

        private string ObtenerFotoBarbero(string ruta)
        {
            const string predeterminada = "~/Imagenes/Barberos/sin-foto.png";
            bool esRutaLocal = !string.IsNullOrWhiteSpace(ruta)
                && System.Text.RegularExpressions.Regex.IsMatch(ruta,
                    @"^~/Imagenes/Barberos/[a-zA-Z0-9_-]+\.(jpg|jpeg|png)$",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            return ResolveUrl(esRutaLocal && System.IO.File.Exists(Server.MapPath(ruta))
                ? ruta : predeterminada);
        }

        private void MostrarServicios()
        {
            var servicios = new ServicioDatos().ListarActivos();
            rptServicios.DataSource = servicios.Select(s => new {
                s.Id, s.Nombre, s.DuracionMinutos, Precio = s.Precio.ToString("C0", Cultura)
            }).ToList();
            rptServicios.DataBind();
            pnlSinServicios.Visible = servicios.Count == 0;
        }

        protected void btnCambiarVista_Click(object sender, EventArgs e)
        {
            ViewState["VerHistorial"] = ((Button)sender).CommandArgument == "Historial";
            IntentarCargarCuenta();
        }

        private void ActualizarVista()
        {
            bool historial = ViewState["VerHistorial"] is bool valor && valor;
            pnlProximos.Visible = !historial;
            pnlHistorial.Visible = historial;
            btnProximos.CssClass = historial ? "cuenta-pestana" : "cuenta-pestana activa";
            btnHistorial.CssClass = historial ? "cuenta-pestana activa" : "cuenta-pestana";
            btnProximos.Attributes["aria-pressed"] = (!historial).ToString().ToLowerInvariant();
            btnHistorial.Attributes["aria-pressed"] = historial.ToString().ToLowerInvariant();
        }

        protected void rptServicios_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int servicioId;
            if (e.CommandName != "Reservar" || !int.TryParse(Convert.ToString(e.CommandArgument), out servicioId))
                return;
            try
            {
                SeleccionarServicio(servicioId);
            }
            catch (SqlException ex)
            {
                Trace.Warn("MiCuenta", "No se pudo consultar el servicio.", ex);
                lblError.Text = "No pudimos consultar el servicio. Intentá nuevamente.";
            }
            catch (ConfigurationErrorsException ex)
            {
                Trace.Warn("MiCuenta", "Falta configurar BarberiaDB.", ex);
                lblError.Text = "No pudimos conectar con la base de datos.";
            }
        }

        private void SeleccionarServicio(int id)
        {
            Servicio servicio = new ServicioDatos().BuscarPorId(id);
            if (servicio == null || !servicio.Activo)
            {
                lblError.Text = "Ese servicio ya no está disponible. Actualizá la página para ver los servicios actuales.";
                return;
            }
            Session["IdServicio"] = servicio.Id;
            Response.Redirect("~/ReservarTurno.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void MostrarConfirmacion()
        {
            if (!(Session["FechaReservaConfirmada"] is DateTime fecha))
                return;
            Session.Remove("FechaReservaConfirmada");
            lblConfirmacion.Text = "¡Turno confirmado para el " + fecha.ToString("dd/MM/yyyy 'a las' HH:mm", Cultura) + "!";
        }
    }
}
