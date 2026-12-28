using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Aplicación_de_turnos_Barberia.Seguridad;
using Datos;
using Dominio;

namespace Aplicación_de_turnos_Barberia.Controles
{
    public partial class ConfiguracionLocal : UserControl
    {
        private int usuario,version,local;
        private string Token => (Session["TokenFormularioBarberia"] ?? Session["TokenFormularioTotalManager"]) + ":configurar-local:" + usuario + ":" + version + ":" + local;

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            foreach (var lista in new[] {ddlPaisTelefono,ddlPaisWhatsAppLocal})
            {
                lista.DataSource=CodigosTelefonicosPais.Todos;lista.DataTextField="Etiqueta";lista.DataValueField="Prefijo";lista.DataBind();
                lista.Items.Insert(0,new ListItem("Seleccioná un país",""));lista.SelectedValue="54";
            }
            var cultura=CultureInfo.GetCultureInfo("es-AR");
            for(int i=1;i<=7;i++) chkDiasLocal.Items.Add(new ListItem(cultura.DateTimeFormat.GetDayName((DayOfWeek)(i%7)),(1<<(i%7)).ToString(CultureInfo.InvariantCulture)));
        }

        public void Inicializar(int usuarioId,int versionCredenciales,int barberiaId)
        {
            usuario=usuarioId;version=versionCredenciales;local=barberiaId;
            hfTokenLocal.Value=Token;
            if(!Page.IsPostBack) Ejecutar(Cargar);
        }

        private void Cargar()
        {
            var datos=new ConfiguracionBarberiaDatos().Leer(usuario,version,local);
            txtNombreLocal.Text=datos.Nombre;
            MostrarTelefono(datos.Telefono,ddlPaisTelefono,txtTelefonoLocal);
            MostrarTelefono(datos.WhatsApp,ddlPaisWhatsAppLocal,txtWhatsAppLocal);
            txtInstagramLocal.Text=datos.Instagram;
            foreach(ListItem dia in chkDiasLocal.Items) dia.Selected=(datos.Horario.Dias & int.Parse(dia.Value,CultureInfo.InvariantCulture))!=0;
            txtAperturaLocal.Text=datos.Horario.Apertura.ToString(@"hh\:mm");
            txtCierreLocal.Text=datos.Horario.Cierre.ToString(@"hh\:mm");
            if(Page is PaginaBarberia) NavegacionBarberia.Establecer(Page,datos);
        }

        private static void MostrarTelefono(string completo,DropDownList pais,TextBox numero)
        {
            CodigosTelefonicosPais.Separar(completo,out string prefijo,out string nacional);
            pais.SelectedValue=prefijo;numero.Text=nacional;
        }

        protected void btnGuardarLocal_Click(object sender,EventArgs e)
        {
            if(usuario<=0 || local<=0 || !string.Equals(Request.Form[hfTokenLocal.UniqueID],Token,StringComparison.Ordinal))
                throw new HttpException(400,"El formulario ya no es válido. Actualizá la página.");
            Ejecutar(()=>
            {
                new ConfiguracionBarberiaDatos().Guardar(usuario,version,local,LeerFormulario());
                Cargar();lblMensajeLocal.Text="Los datos de tu barbería quedaron guardados.";
            });
        }

        private Barberia LeerFormulario()
        {
            int dias=0;
            foreach(ListItem dia in chkDiasLocal.Items) if(dia.Selected) dias|=int.Parse(dia.Value,CultureInfo.InvariantCulture);
            if(!TimeSpan.TryParseExact(txtAperturaLocal.Text,@"hh\:mm",CultureInfo.InvariantCulture,out var abre)
                || !TimeSpan.TryParseExact(txtCierreLocal.Text,@"hh\:mm",CultureInfo.InvariantCulture,out var cierra))
                throw new ArgumentException("Completá la hora de apertura y de cierre.");
            return new Barberia
            {
                Nombre=txtNombreLocal.Text,Instagram=txtInstagramLocal.Text,
                Telefono=TelefonoOpcional(ddlPaisTelefono,txtTelefonoLocal),
                WhatsApp=TelefonoOpcional(ddlPaisWhatsAppLocal,txtWhatsAppLocal),
                Horario=new HorarioAtencionBarberia(dias,(int)abre.TotalMinutes,(int)cierra.TotalMinutes)
            };
        }

        private static string TelefonoOpcional(DropDownList pais,TextBox numero) => string.IsNullOrWhiteSpace(numero.Text)
            ? string.Empty : ReglasPreferenciaWhatsApp.UnirTelefono(pais.SelectedValue,numero.Text);

        private void Ejecutar(Action accion)
        {
            try {accion();}
            catch(ArgumentException ex) {lblMensajeLocal.Text=Server.HtmlEncode(ex.Message);}
            catch(UnauthorizedAccessException) {throw new HttpException(403,"Tu cuenta no puede configurar esta barbería.");}
            catch(SqlException) {throw new HttpException(503,"No pudimos guardar o consultar los datos. Intentá nuevamente.");}
            catch(ConfigurationErrorsException) {throw new HttpException(503,"No pudimos consultar la configuración. Intentá nuevamente.");}
        }
    }
}
