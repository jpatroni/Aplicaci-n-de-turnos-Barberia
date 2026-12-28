using System.Globalization;
using System.Text.RegularExpressions;

namespace Dominio
{
    public static class RutasFotosBarberos
    {
        public const string Predeterminada = "~/Imagenes/Barberos/sin-foto.png";

        public static bool EsNuevaPropia(string? ruta, int barberiaId)
        {
            return barberiaId > 0 && ruta != null && Regex.IsMatch(ruta,
                @"\A~/Imagenes/Barberos/" + barberiaId.ToString(CultureInfo.InvariantCulture)
                    + @"/[a-f0-9]{32}\.jpg\z", RegexOptions.CultureInvariant);
        }

        // Compatibilidad con las fotos públicas guardadas antes del multitenant.
        public static bool EsLegada(string? ruta)
        {
            return ruta != null && Regex.IsMatch(ruta,
                @"\A~/Imagenes/Barberos/[a-zA-Z0-9_-]+\.(jpg|jpeg|png)\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        public static bool PermiteAsignacionNueva(string? ruta, int barberiaId)
        {
            return barberiaId > 0 && (string.IsNullOrEmpty(ruta)
                || ruta == Predeterminada || EsNuevaPropia(ruta, barberiaId));
        }
    }
}
