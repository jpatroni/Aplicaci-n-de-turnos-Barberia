using System;
using System.IO;
using System.Net.Sockets;
using Datos;
using MailKit;
using MailKit.Net.Smtp;

namespace Notificaciones
{
    public sealed class ProcesadorCorreos
    {
        private readonly ConfiguracionCorreo configuracion;
        private readonly IEnviadorCorreo enviador;
        private readonly RecuperacionContrasenaDatos datos;
        private readonly Func<DateTime> reloj;
        public ProcesadorCorreos(ConfiguracionCorreo configuracion,IEnviadorCorreo? enviador=null,
            RecuperacionContrasenaDatos? datos=null,Func<DateTime>? reloj=null)
        { this.configuracion=configuracion;this.enviador=enviador??new EnviadorSmtp(configuracion);this.datos=datos??new RecuperacionContrasenaDatos();this.reloj=reloj??(()=>DateTime.UtcNow); }

        public int Procesar(int maximo=5) => Procesar(maximo, null);

        public int Procesar(int maximo, Func<bool>? continuar)
        {
            if(maximo<1 || maximo>20) throw new ArgumentOutOfRangeException(nameof(maximo));
            if(continuar!=null && !continuar()) return 0;
            datos.LimpiarIntentos(reloj()); int enviados=0;
            for(int i=0;i<maximo;i++)
            {
                if(continuar!=null && !continuar()) break;
                var tomado=datos.TomarCorreo(reloj()); if(tomado==null) break;
                var vigente=datos.LeerCorreoVigente(tomado,reloj());
                if(vigente==null) { datos.CompletarCorreo(tomado,2,reloj());continue; }
                try
                {
                    string texto;
                    if(vigente.Tipo==1)
                    {
                        string token=CriptografiaRecuperacion.Token(configuracion.ClaveRecuperacion,vigente.Nonce);
                        if(!CriptografiaRecuperacion.Iguales(CriptografiaRecuperacion.HashToken(token),vigente.TokenHash))
                        { datos.CompletarCorreo(tomado,2,reloj());continue; }
                        string url=new Uri(configuracion.UrlPublica,"RestablecerContrasena.aspx?solicitud="+vigente.RecuperacionId.ToString("N")+"#token="+token).AbsoluteUri;
                        texto="Recibimos una solicitud para restablecer tu contraseña en "+vigente.NombreLocal+".\n\n"+
                            "Abrí este enlace para elegir una contraseña nueva:\n"+url+"\n\n"+
                            "El enlace vence a los 30 minutos de solicitarlo y solo se puede usar una vez.\n"+
                            "Si no lo solicitaste, podés ignorar este correo. Tu contraseña sigue igual.";
                    }
                    else texto="La contraseña de tu cuenta en "+vigente.NombreLocal+" fue actualizada.\n\n"+
                        "Si no hiciste este cambio, solicitá un restablecimiento desde el ingreso de BarberUP y contactá a la administración.\n"+
                        new Uri(configuracion.UrlPublica,"Ingresar.aspx").AbsoluteUri;
                    enviador.Enviar(new MensajeCorreo { Para=vigente.Email,Asunto=vigente.Tipo==1?"Restablecé tu contraseña de BarberUP":"Tu contraseña de BarberUP fue actualizada",
                        Texto=texto,IdMensaje="barberup-recuperacion-"+vigente.Id+"@"+configuracion.Remitente.Split('@')[1] });
                    datos.CompletarCorreo(tomado,1,reloj()); enviados++;
                }
                catch(Exception ex) when(ex is IOException || ex is SocketException || ex is TimeoutException || ex is CommandException || ex is ProtocolException || ex is MailKit.Security.AuthenticationException || ex is MailKit.Security.SslHandshakeException)
                {
                    bool permanente=ex is SmtpCommandException smtp && (int)smtp.StatusCode>=500;
                    datos.CompletarCorreo(tomado,permanente || vigente.Intentos>=5?3:0,reloj(),ex.GetType().Name);
                }
            }
            return enviados;
        }
    }
}
