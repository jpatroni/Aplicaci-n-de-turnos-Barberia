using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using System.Web.UI;
using System.Web.Routing;

namespace Aplicación_de_turnos_Barberia
{
    public class Global : System.Web.HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            RouteTable.Routes.MapPageRoute("InicioBarberia", "b/{barberia}", "~/Default.aspx");
            RouteTable.Routes.MapPageRoute("ServiciosBarberia", "b/{barberia}/servicios", "~/Servicios.aspx");
            RouteTable.Routes.MapPageRoute("IngresoBarberia", "b/{barberia}/ingresar", "~/Ingresar.aspx");
            RouteTable.Routes.MapPageRoute("RecuperacionBarberia", "b/{barberia}/recuperar", "~/RecuperarContrasena.aspx");
            RouteTable.Routes.MapPageRoute("ReservaBarberia", "b/{barberia}/reservar", "~/ReservarTurno.aspx");
            RouteTable.Routes.MapPageRoute("CuentaBarberia", "b/{barberia}/mi-cuenta", "~/MiCuenta.aspx");
            RouteTable.Routes.MapPageRoute("AvisosBarberia", "b/{barberia}/avisos", "~/AvisosTurnos.aspx");
            RouteTable.Routes.MapPageRoute("RegistroExitosoBarberia", "b/{barberia}/registro-exitoso", "~/RegistroExitoso.aspx");
            RouteTable.Routes.MapPageRoute(
                "RegistroBarberia", "b/{barberia}/registro", "~/RegistrateForm.aspx");

            ValidationSettings.UnobtrusiveValidationMode =
        UnobtrusiveValidationMode.None;
        }
    }
}
