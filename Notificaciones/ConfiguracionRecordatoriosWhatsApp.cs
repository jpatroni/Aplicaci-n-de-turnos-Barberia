using System;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace Notificaciones
{
    public sealed class ConfiguracionRecordatoriosWhatsApp
    {
        public int BarberiaId { get; private set; }
        public string IdNumeroTelefono { get; private set; } = "";
        [JsonIgnore]
        public string TokenAcceso { get; private set; } = "";
        public string VersionApi { get; private set; } = "";
        public string NombrePlantilla { get; private set; } = "";
        public string Idioma { get; private set; } = "";
        public bool Habilitado { get; private set; }

        public static ConfiguracionRecordatoriosWhatsApp Crear(int barberiaId, string idNumeroTelefono,
            string token, string versionApi, string nombrePlantilla, string idioma, bool habilitado = false)
        {
            versionApi = versionApi ?? string.Empty;
            nombrePlantilla = nombrePlantilla ?? string.Empty;
            idioma = idioma ?? string.Empty;
            if (barberiaId <= 0 || string.IsNullOrEmpty(idNumeroTelefono)
                || !idNumeroTelefono.All(c => c >= '0' && c <= '9')
                || string.IsNullOrWhiteSpace(token) || token.Any(c => char.IsControl(c) || char.IsWhiteSpace(c))
                || !Regex.IsMatch(versionApi, @"\Av[0-9]+\.[0-9]+\z")
                || !Regex.IsMatch(nombrePlantilla, @"\A[a-z0-9_]{1,512}\z")
                || !Regex.IsMatch(idioma, @"\A[a-z]{2,3}(?:_[A-Z]{2})?\z"))
                throw new ConfigurationErrorsException("La configuración de WhatsApp no tiene los datos o el formato esperados.");
            return new ConfiguracionRecordatoriosWhatsApp { BarberiaId = barberiaId, IdNumeroTelefono = idNumeroTelefono,
                TokenAcceso = token, VersionApi = versionApi, NombrePlantilla = nombrePlantilla, Idioma = idioma, Habilitado = habilitado };
        }

        public static ConfiguracionRecordatoriosWhatsApp Cargar(int barberiaId, Func<string, string?>? leer = null)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            leer = leer ?? Environment.GetEnvironmentVariable;
            string prefijo = "BARBERUP_WHATSAPP_" + barberiaId.ToString(CultureInfo.InvariantCulture) + "_";
            return Crear(barberiaId, leer(prefijo + "PHONE_NUMBER_ID") ?? "", leer(prefijo + "TOKEN") ?? "",
                leer(prefijo + "API_VERSION") ?? "", leer(prefijo + "TEMPLATE") ?? "", leer(prefijo + "LANGUAGE") ?? "",
                string.Equals(leer(prefijo + "ENABLED"), "true", StringComparison.OrdinalIgnoreCase));
        }

        internal ConfiguracionWhatsApp CrearTransporte()
        {
            return new ConfiguracionWhatsApp { BarberiaId = BarberiaId, IdNumeroTelefono = IdNumeroTelefono,
                TokenAcceso = TokenAcceso, VersionApi = VersionApi };
        }
    }
}
