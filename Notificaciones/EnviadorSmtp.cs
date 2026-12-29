using System;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Notificaciones
{
    public sealed class MensajeCorreo
    {
        public string Para { get; set; } = "";
        public string Asunto { get; set; } = "";
        public string Texto { get; set; } = "";
        public string IdMensaje { get; set; } = "";
    }
    public interface IEnviadorCorreo { void Enviar(MensajeCorreo mensaje); }

    public sealed class EnviadorSmtp : IEnviadorCorreo
    {
        private readonly ConfiguracionCorreo configuracion;
        private readonly int tiempoEsperaMs;
        public EnviadorSmtp(ConfiguracionCorreo configuracion) : this(configuracion, 15000) { }
        public EnviadorSmtp(ConfiguracionCorreo configuracion, int tiempoEsperaMs)
        {
            if(tiempoEsperaMs<1000 || tiempoEsperaMs>30000)throw new ArgumentOutOfRangeException(nameof(tiempoEsperaMs));
            this.configuracion=configuracion;this.tiempoEsperaMs=tiempoEsperaMs;
        }
        private SmtpClient Conectar()
        {
            var cliente=new SmtpClient { Timeout=tiempoEsperaMs };
            try
            {
                cliente.Connect(configuracion.Host,configuracion.Puerto,
                    configuracion.Puerto==465?SecureSocketOptions.SslOnConnect:SecureSocketOptions.StartTls);
                cliente.Authenticate(configuracion.Remitente,configuracion.Password);
                return cliente;
            }
            catch { cliente.Dispose(); throw; }
        }
        public void ProbarConexion()
        { using(var cliente=Conectar()) cliente.Disconnect(true); }

        public void Enviar(MensajeCorreo mensaje)
        {
            var contenido=new MimeMessage();
            contenido.From.Add(new MailboxAddress("BarberUP",configuracion.Remitente));
            contenido.To.Add(MailboxAddress.Parse(mensaje.Para));
            contenido.Subject=mensaje.Asunto; contenido.MessageId=mensaje.IdMensaje;
            contenido.Body=new TextPart("plain") { Text=mensaje.Texto };
            using(var cliente=Conectar())
            {
                cliente.Send(contenido);
                // Una desconexión posterior a la aceptación no vuelve a programar el mensaje.
                try { cliente.Disconnect(true); } catch { }
            }
        }
    }
}
