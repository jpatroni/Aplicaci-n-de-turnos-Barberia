using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Datos;
using Aplicación_de_turnos_Barberia.Seguridad;
namespace Aplicación_de_turnos_Barberia
{
    public partial class Servicios : PaginaBarberia
    {
        protected override string RutaPublicaSinEnlace { get { return "ServiciosBarberia"; } }


        /// recorrido : Elegir servicio → evento del Repeater → SeleccionarServicio → Reserva

        // Elige la foto de presentación; los datos del servicio siguen viniendo de SQL.
        protected string ObtenerImagenServicio(string nombre)
        {
            return Presentacion.ImagenesServicios.ObtenerRuta(nombre);
        }

        // Consulta los servicios activos y carga los controles de la página.
        private void CargarServicios()
        {
            ServicioDatos datos = new ServicioDatos();
            var servicios = datos.ListarPorBarberia(BarberiaId).Where(s => s.Activo).ToList();

            rptServicios.DataSource = servicios;
            rptServicios.DataBind();

           }

        // Guarda el servicio elegido y abre la pantalla de reserva.
        private void SeleccionarServicio(object argumento)
        {
            int idServicio;

            if (!int.TryParse(Convert.ToString(argumento), out idServicio))
            {
                return;
            }

            var servicio = new ServicioDatos().BuscarPorId(idServicio, BarberiaId);
            if (servicio == null || !servicio.Activo) return;
            Session["IdServicio"] = servicio.Id;
            Session["BarberiaSeleccionReserva"] = BarberiaId;

            Response.Redirect(NavegacionBarberia.Url(this, "Reserva"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // Recibe la acción del botón de una tarjeta.
        protected void rptServicios_ItemCommand(
            object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SeleccionarServicio")
            {
                SeleccionarServicio(e.CommandArgument);
            }
        }
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarServicios();
            }
        }

    }
}
