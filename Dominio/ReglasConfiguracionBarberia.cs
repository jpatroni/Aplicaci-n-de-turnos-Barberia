using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Dominio
{
    public static class ReglasConfiguracionBarberia
    {
        public static Barberia Normalizar(Barberia datos)
        {
            if (datos == null) throw new ArgumentNullException(nameof(datos));
            string nombre = (datos.Nombre ?? string.Empty).Trim();
            if (nombre.Length < 2 || nombre.Length > 100 || nombre.Any(char.IsControl))
                throw new ArgumentException("El nombre de la barbería debe tener entre 2 y 100 caracteres.");
            return new Barberia
            {
                Nombre = nombre, Telefono = TelefonoOpcional(datos.Telefono),
                WhatsApp = TelefonoOpcional(datos.WhatsApp), Instagram = NormalizarInstagram(datos.Instagram),
                Horario = datos.Horario ?? throw new ArgumentException("Completá los días y horarios de atención.")
            };
        }

        private static string TelefonoOpcional(string valor) => string.IsNullOrWhiteSpace(valor)
            ? string.Empty : ReglasPreferenciaWhatsApp.NormalizarTelefono(valor);

        public static string NormalizarInstagram(string valor)
        {
            string usuario = (valor ?? string.Empty).Trim();
            if (usuario.Length == 0) return string.Empty;
            if (usuario.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                if (!Uri.TryCreate(usuario, UriKind.Absolute, out var url) || url.Scheme != "https"
                    || (url.Host != "instagram.com" && url.Host != "www.instagram.com")
                    || url.UserInfo.Length > 0 || !url.IsDefaultPort || url.Query.Length > 0 || url.Fragment.Length > 0)
                    throw InstagramInvalido();
                usuario = url.AbsolutePath.Trim('/');
            }
            if (usuario.StartsWith("@", StringComparison.Ordinal)) usuario = usuario.Substring(1);
            if (!Regex.IsMatch(usuario, @"\A[A-Za-z0-9_](?:[A-Za-z0-9_.]{0,28}[A-Za-z0-9_])?\z") || usuario.Contains(".."))
                throw InstagramInvalido();
            return usuario;
        }

        private static ArgumentException InstagramInvalido() => new ArgumentException("Ingresá el usuario de Instagram, por ejemplo @tu_barberia, o su enlace https://www.instagram.com/tu_barberia/.");
    }
}
