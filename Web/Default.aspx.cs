using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using Aplicación_de_turnos_Barberia.Presentacion;
using Datos;
using Dominio;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class WebForm1 : PaginaBarberia
    {
        private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

        protected override string RutaPublicaSinEnlace { get { return "InicioBarberia"; } }

        protected override void OnPreInit(EventArgs e)
        {
            // TotalManager no pertenece a un local: desde el dominio vuelve a su panel.
            if (RouteData.Values["barberia"] == null
                && Session["PerfilUsuario"] is PerfilUsuario perfil && perfil == PerfilUsuario.TotalManager)
            {
                Response.Redirect("~/TotalManager.aspx");
                return;
            }
            base.OnPreInit(e);
        }

        protected string Saludo
        {
            get
            {
                var cliente = Session["Cliente"] as Cliente;
                return cliente == null ? "Tu estilo. Tu momento." : "¡Hola, " + cliente.Nombre + "!";
            }
        }

        protected string UrlCuenta { get { return ((Site)Master).DestinoCuenta; } }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["Cliente"] is Cliente)
            {
                Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
            }
            if (IsPostBack) return;
            IntentarCargar(CargarServicios, "servicios");
            IntentarCargar(CargarBarberos, "barberos");
            IntentarCargar(CargarProximoTurno, "próximo turno");
        }

        private void IntentarCargar(Action cargar, string seccion)
        {
            try { cargar(); }
            catch (SqlException ex) { MostrarErrorCarga(seccion, ex); }
            catch (ConfigurationErrorsException ex) { MostrarErrorCarga(seccion, ex); }
        }

        private void MostrarErrorCarga(string seccion, Exception error)
        {
            Trace.Warn("Inicio", "No se pudo cargar " + seccion + ".", error);
            lblAvisoInicio.Text = "Algunos datos no pudieron cargarse. Podés volver a intentar actualizando la página.";
        }

        private void CargarServicios()
        {
            var servicios = new ServicioDatos().ListarPorBarberia(BarberiaId).Where(s => s.Activo).ToList();
            rptInicioServicios.DataSource = servicios;
            rptInicioServicios.DataBind();
            pnlSinServiciosInicio.Visible = servicios.Count == 0;
        }

        private void CargarBarberos()
        {
            var barberos = new BarberoDatos().ListarPorBarberia(BarberiaId).Where(b => b.Activo).ToList();
            rptBarberos.DataSource = barberos;
            rptBarberos.DataBind();
            pnlSinBarberosInicio.Visible = barberos.Count == 0;
        }

        private void CargarProximoTurno()
        {
            var cliente = Session["Cliente"] as Cliente;
            if (cliente == null || !(Session["PerfilUsuario"] is PerfilUsuario perfil)
                || perfil != PerfilUsuario.Cliente) return;
            DateTime ahora = HorarioTurnos.Ahora;
            var turno = new TurnoDatos().ListarPorCliente(cliente.Id, BarberiaId)
                .Where(t => ReglasTurno.EsProximo(t, ahora))
                .OrderBy(t => t.FechaHora).FirstOrDefault();
            if (turno != null) MostrarProximoTurno(turno);
        }

        private void MostrarProximoTurno(Turno turno)
        {
            litProximoServicio.Text = turno.Servicio.Nombre;
            litProximaFecha.Text = turno.FechaHora.ToString("dddd d 'de' MMMM", Cultura);
            litProximaHora.Text = turno.FechaHora.ToString("HH:mm", Cultura);
            litProximoBarbero.Text = turno.Barbero.Nombre + " " + turno.Barbero.Apellido;
            pnlProximoTurno.Visible = true;
            pnlSinTurno.Visible = false;
        }

        protected void rptInicioServicios_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int id;
            if (e.CommandName != "Reservar" || !int.TryParse(Convert.ToString(e.CommandArgument), out id))
                return;
            IntentarCargar(() => SeleccionarServicio(id), "servicio elegido");
        }

        private void SeleccionarServicio(int id)
        {
            var servicio = new ServicioDatos().BuscarPorId(id, BarberiaId);
            if (servicio == null || !servicio.Activo)
            {
                lblAvisoInicio.Text = "Ese servicio ya no está disponible. Actualizá la página para ver el catálogo.";
                return;
            }
            Session["IdServicio"] = servicio.Id;
            Session["BarberiaSeleccionReserva"] = BarberiaId;
            Response.Redirect(NavegacionBarberia.Url(this, "Reserva"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected string ObtenerImagenServicio(object nombre)
        {
            return ResolveUrl(ImagenesServicios.ObtenerRuta(Convert.ToString(nombre)));
        }

        protected string UrlReservaBarbero(object id)
        {
            return NavegacionBarberia.Url(this, "Reserva") + "?idBarbero="
                + Convert.ToInt32(id).ToString(CultureInfo.InvariantCulture);
        }

        protected string ObtenerIconoServicio(object nombre)
        {
            return Convert.ToString(nombre).IndexOf("barba", StringComparison.OrdinalIgnoreCase) >= 0
                ? "#icon-navaja" : "#icon-tijera";
        }

        protected string FormatearPrecio(object precio)
        {
            return Convert.ToDecimal(precio).ToString("C0", Cultura);
        }

        protected string ObtenerFotoLocal(object fotoUrl)
        {
            return ResolveUrl(Archivos.AlmacenFotosBarberos.RutaParaMostrar(Convert.ToString(fotoUrl),
                BarberiaId, ruta => System.IO.File.Exists(Server.MapPath(ruta))));
        }
    }
}
