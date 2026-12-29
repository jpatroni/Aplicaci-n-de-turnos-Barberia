using System;
using Aplicación_de_turnos_Barberia.Seguridad;

namespace Aplicación_de_turnos_Barberia
{
    public partial class ConfiguracionBarberia : PaginaAdministracion
    {
        protected void Page_Load(object sender,EventArgs e) => formularioLocal.Inicializar((int)Session["UsuarioId"],(int)Session["VersionCredenciales"],BarberiaId);
    }
}
