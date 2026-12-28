using System;
using System.Text.RegularExpressions;

namespace Dominio
{
    public static class ReglasAltaBarberia
    {
        public static string Validar(AltaBarberia? solicitud)
        {
            if (solicitud == null) return "Completá los datos del local.";
            if (string.IsNullOrWhiteSpace(solicitud.Nombre) || solicitud.Nombre.Length > 100)
                return "Ingresá un nombre de hasta 100 caracteres.";
            if (string.IsNullOrEmpty(solicitud.Slug) || solicitud.Slug.Length > 80
                || !Regex.IsMatch(solicitud.Slug, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z"))
                return "El enlace admite letras minúsculas, números y guiones entre palabras (hasta 80 caracteres).";
            if (!ReglasRegistro.EsEmailValido(solicitud.EmailAdministracion))
                return "Ingresá un correo válido para Administración.";
            if (!EsHashValido(solicitud.HashAdministracion)) return "No se pudo preparar la contraseña de Administración.";
            bool recepcion = !string.IsNullOrEmpty(solicitud.EmailRecepcion) || !string.IsNullOrEmpty(solicitud.HashRecepcion);
            if (recepcion && (!ReglasRegistro.EsEmailValido(solicitud.EmailRecepcion) || !EsHashValido(solicitud.HashRecepcion)))
                return "Completá el correo y la contraseña de Recepción.";
            if (recepcion && string.Equals(solicitud.EmailAdministracion, solicitud.EmailRecepcion, StringComparison.OrdinalIgnoreCase))
                return "Administración y Recepción necesitan correos distintos.";
            return string.Empty;
        }

        public static bool EsHashValido(string? hash)
        {
            if (hash == null || hash.Length == 0 || hash.Length > 255) return false;
            string[] partes = hash.Split('$');
            if (partes.Length != 4 || partes[0] != "pbkdf2-sha256" || partes[1] != "600000") return false;
            try { return Convert.FromBase64String(partes[2]).Length == 16 && Convert.FromBase64String(partes[3]).Length == 32; }
            catch (FormatException) { return false; }
        }
    }
}
