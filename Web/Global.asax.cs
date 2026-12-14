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
            RouteTable.Routes.MapPageRoute(
                "RegistroBarberia", "b/{barberia}/registro", "~/RegistrateForm.aspx");

            ValidationSettings.UnobtrusiveValidationMode =
        UnobtrusiveValidationMode.None;
        }
    }
}
