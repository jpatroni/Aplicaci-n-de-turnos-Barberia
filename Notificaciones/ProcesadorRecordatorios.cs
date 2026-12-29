using System;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using Datos;
using MailKit;
using MailKit.Net.Smtp;

namespace Notificaciones
{
    public sealed class ProcesadorRecordatorios
    {
        private readonly ConfiguracionCorreo configuracion;
        private readonly IEnviadorCorreo enviador;
        private readonly RecordatorioTurnoDatos datos;
        private readonly Func<DateTime> reloj;
        public ProcesadorRecordatorios(ConfiguracionCorreo configuracion,IEnviadorCorreo? enviador=null,
            RecordatorioTurnoDatos? datos=null,Func<DateTime>? reloj=null)
        {
            this.configuracion=configuracion;this.enviador=enviador??new EnviadorSmtp(configuracion);
            this.datos=datos??new RecordatorioTurnoDatos();this.reloj=reloj??(()=>DateTime.UtcNow);
        }

        public int Procesar(int maximo=5) => Procesar(maximo, null);

        public int Procesar(int maximo, Func<bool>? continuar)
        {
            if(maximo<1 || maximo>20)throw new ArgumentOutOfRangeException(nameof(maximo));
            if(continuar!=null && !continuar())return 0;
            datos.Preparar(reloj());int enviados=0;
            for(int i=0;i<maximo;i++)
            {
                if(continuar!=null && !continuar())break;
                var tomado=datos.Tomar(reloj());if(tomado==null)break;
                var vigente=datos.LeerVigente(tomado,reloj());
                if(vigente==null){datos.Completar(tomado,2,reloj(),"TurnoNoVigente");continue;}
                try
                {
                    enviador.Enviar(CrearMensaje(vigente));
                    datos.Completar(tomado,1,reloj());enviados++;
                }
                catch(Exception ex) when(ex is IOException || ex is SocketException || ex is TimeoutException
                    || ex is CommandException || ex is ProtocolException || ex is MailKit.Security.AuthenticationException || ex is MailKit.Security.SslHandshakeException)
                {
                    bool permanente=ex is SmtpCommandException smtp && (int)smtp.StatusCode>=500;
                    datos.Completar(tomado,permanente||vigente.Intentos>=5?3:0,reloj(),ex.GetType().Name);
                }
            }
            return enviados;
        }

        private MensajeCorreo CrearMensaje(Dominio.RecordatorioTurnoPendiente recordatorio)
        {
            var cultura=CultureInfo.GetCultureInfo("es-AR");
            string fecha=recordatorio.FechaHoraLocal.ToString("dddd d 'de' MMMM 'a las' HH:mm",cultura);
            string url=new Uri(configuracion.UrlPublica,"b/"+Uri.EscapeDataString(recordatorio.Slug)+"/ingresar").AbsoluteUri;
            return new MensajeCorreo
            {
                Para=recordatorio.Email,Asunto="Tu turno en "+recordatorio.NombreLocal+" es mañana",
                Texto="Hola "+recordatorio.Cliente+".\n\nTe recordamos tu turno en "+recordatorio.NombreLocal+":\n"+
                    fecha+" (hora de Argentina).\nServicio: "+recordatorio.Servicio+".\nBarbero: "+recordatorio.Barbero+".\n\n"+
                    "Para consultar tu reserva, ingresá a tu cuenta desde el enlace de tu barbería:\n"+url+"\n\n"+
                    "Si necesitás hacer un cambio, contactá a tu barbería.\nBarberUP",
                IdMensaje="barberup-recordatorio-"+recordatorio.Id+"@"+configuracion.Remitente.Split('@')[1]
            };
        }
    }
}
