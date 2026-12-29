using System;
using System.Web;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class ConfigurarLocal : PaginaTotalManager
    {
        protected void Page_Load(object sender,EventArgs e)
        {
            if(!int.TryParse(Request.QueryString["local"],out int local) || local<=0) throw new HttpException(404,"Elegí una barbería desde TotalManager.");
            formularioLocal.Inicializar(TotalManagerId,(int)Session["VersionCredenciales"],local);
        }
    }
}
