using System;
using System.Configuration;
using System.Security;
using Dominio;

namespace Notificaciones
{
    public sealed class ConfiguracionCorreo
    {
        public string Host { get; private set; } = "";
        public int Puerto { get; private set; }
        public string Remitente { get; private set; } = "";
        public string Password { get; private set; } = "";
        public Uri UrlPublica { get; private set; } = null!;
        public byte[] ClaveRecuperacion { get; private set; } = Array.Empty<byte>();

        public static string? LeerVariable(string nombre)
        {
            string valor = Environment.GetEnvironmentVariable(nombre);
            if (!string.IsNullOrEmpty(valor)) return valor;
            // IIS Express y la herramienta local comparten la configuración privada del operador.
            if (Environment.UserInteractive)
                try { return Environment.GetEnvironmentVariable(nombre, EnvironmentVariableTarget.User); }
                catch (SecurityException) { }
            return null;
        }

        public static ConfiguracionCorreo Cargar(Func<string, string?>? leer = null)
        {
            leer = leer ?? LeerVariable;
            if (!string.Equals(leer("BARBERUP_MAIL_ENABLED"), "true", StringComparison.OrdinalIgnoreCase))
                throw new ConfigurationErrorsException("El envío de correos no está activado.");
            string remitente = leer("BARBERUP_MAIL_FROM") ?? "";
            string host = leer("BARBERUP_MAIL_HOST") ?? "";
            string password = leer("BARBERUP_MAIL_PASSWORD") ?? "";
            if (!ReglasRegistro.EsEmailValido(remitente) || Uri.CheckHostName(host) == UriHostNameType.Unknown
                || password.Length == 0 || !int.TryParse(leer("BARBERUP_MAIL_PORT"), out int puerto)
                || (puerto != 465 && puerto != 587))
                throw new ConfigurationErrorsException("La configuración de correos no está completa.");
            if (!Uri.TryCreate(leer("BARBERUP_PUBLIC_URL"), UriKind.Absolute, out var url)
                || (url.Scheme != Uri.UriSchemeHttps && !(url.IsLoopback && url.Scheme == Uri.UriSchemeHttp))
                || url.UserInfo.Length > 0 || url.Query.Length > 0 || url.Fragment.Length > 0)
                throw new ConfigurationErrorsException("La dirección pública de recuperación no es válida.");
            byte[] clave;
            try { clave = Convert.FromBase64String(leer("BARBERUP_RESET_KEY") ?? ""); }
            catch (FormatException) { throw new ConfigurationErrorsException("La clave de recuperación no es válida."); }
            if (clave.Length != 32) throw new ConfigurationErrorsException("La clave de recuperación no es válida.");
            return new ConfiguracionCorreo { Host=host, Puerto=puerto, Remitente=remitente, Password=password,
                UrlPublica=new Uri(url.AbsoluteUri.TrimEnd('/')+"/"), ClaveRecuperacion=clave };
        }

        public static bool EstaConfigurado()
        {
            try { Cargar(); return true; }
            catch (ConfigurationErrorsException) { return false; }
        }
    }
}
