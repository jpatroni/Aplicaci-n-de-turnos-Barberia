using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Notificaciones;

namespace Herramientas.WhatsApp
{
    internal sealed class AlmacenEmisorPrivado
    {
        private readonly string carpeta;
        internal AlmacenEmisorPrivado(string carpeta)
        {
            if (string.IsNullOrWhiteSpace(carpeta) || !Path.IsPathRooted(carpeta))
                throw new ArgumentException("La carpeta privada debe tener una ruta absoluta.", nameof(carpeta));
            this.carpeta = Path.GetFullPath(carpeta);
            for (var actual = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); actual != null; actual = actual.Parent)
            {
                if (!File.Exists(Path.Combine(actual.FullName, "Barberia.sln"))) continue;
                string raiz = actual.FullName.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (this.carpeta.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(this.carpeta, actual.FullName, StringComparison.OrdinalIgnoreCase))
                    throw new ConfigurationErrorsException("La configuración privada debe guardarse fuera del repositorio.");
                break;
            }
        }
        internal static AlmacenEmisorPrivado DelUsuario()
        {
            string baseLocal = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(baseLocal) || !Path.IsPathRooted(baseLocal))
                throw new ConfigurationErrorsException("No está disponible la carpeta privada de este usuario de Windows.");
            return new AlmacenEmisorPrivado(Path.Combine(baseLocal, "BarberUP", "WhatsApp"));
        }

        internal void Guardar(ConfiguracionRecordatoriosWhatsApp configuracion)
        {
            if (configuracion.Habilitado) throw new InvalidOperationException("La herramienta solo guarda configuraciones con los envíos desactivados.");
            string json = JsonConvert.SerializeObject(new { formato = 1, barberiaId = configuracion.BarberiaId,
                emisor = configuracion.IdNumeroTelefono, token = configuracion.TokenAcceso, version = configuracion.VersionApi,
                plantilla = configuracion.NombrePlantilla, idioma = configuracion.Idioma });
            byte[] texto = Encoding.UTF8.GetBytes(json);
            byte[] protegido;
            try { protegido = ProtectedData.Protect(texto, Entropia(configuracion.BarberiaId), DataProtectionScope.CurrentUser); }
            finally { Array.Clear(texto, 0, texto.Length); }
            Directory.CreateDirectory(carpeta);
            string temporal = Path.Combine(carpeta, "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var archivo = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    archivo.Write(protegido, 0, protegido.Length);
                string destino = Ruta(configuracion.BarberiaId);
                if (File.Exists(destino)) File.Replace(temporal, destino, null);
                else File.Move(temporal, destino);
            }
            finally { if (File.Exists(temporal)) File.Delete(temporal); }
        }

        internal ConfiguracionRecordatoriosWhatsApp Leer(int barberiaId)
        {
            byte[]? texto = null;
            try
            {
                texto = ProtectedData.Unprotect(File.ReadAllBytes(Ruta(barberiaId)), Entropia(barberiaId), DataProtectionScope.CurrentUser);
                var datos = JObject.Parse(Encoding.UTF8.GetString(texto));
                if (datos["formato"]?.Type != JTokenType.Integer || (int?)datos["formato"] != 1
                    || datos["barberiaId"]?.Type != JTokenType.Integer || (int?)datos["barberiaId"] != barberiaId)
                    throw new ConfigurationErrorsException("El archivo privado no corresponde a esta barbería.");
                return ConfiguracionRecordatoriosWhatsApp.Crear(barberiaId, Texto(datos, "emisor"), Texto(datos, "token"),
                    Texto(datos, "version"), Texto(datos, "plantilla"), Texto(datos, "idioma"));
            }
            catch (Exception ex) when (ex is CryptographicException || ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
            { throw new ConfigurationErrorsException("No se pudo abrir la configuración privada con este usuario de Windows."); }
            finally { if (texto != null) Array.Clear(texto, 0, texto.Length); }
        }

        internal string Ruta(int barberiaId)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            return Path.Combine(carpeta, "barberia-" + barberiaId.ToString(CultureInfo.InvariantCulture) + ".bin");
        }
        private static byte[] Entropia(int barberiaId) => Encoding.UTF8.GetBytes("BarberUP.WhatsApp.Local.v1/" + barberiaId.ToString(CultureInfo.InvariantCulture));
        private static string Texto(JObject datos, string campo)
        {
            if (datos[campo]?.Type != JTokenType.String) throw new ConfigurationErrorsException("El archivo privado no contiene los campos esperados.");
            return (string)datos[campo]!;
        }
    }
}
