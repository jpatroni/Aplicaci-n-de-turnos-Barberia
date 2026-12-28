using System;
using System.Configuration;
using System.Text;
using Newtonsoft.Json;

namespace Notificaciones
{
    public sealed class ConfiguracionProgramadorAvisos
    {
        public Uri Destino { get; private set; } = null!;
        [JsonIgnore] public string ClaveActual { get; private set; } = "";
        [JsonIgnore] public string ClaveSiguiente { get; private set; } = "";
        public bool ProcesarEnvios { get; private set; }

        public static bool Habilitado(Func<string, string?>? leer = null)
        {
            leer = leer ?? Environment.GetEnvironmentVariable;
            return string.Equals(leer("BARBERUP_JOB_ENABLED"), "true", StringComparison.OrdinalIgnoreCase);
        }

        public static ConfiguracionProgramadorAvisos Cargar(Func<string, string?>? leer = null)
        {
            leer = leer ?? Environment.GetEnvironmentVariable;
            if (!Habilitado(leer)) throw new ConfigurationErrorsException("El programador no esta activado.");
            string actual = leer("BARBERUP_QSTASH_CURRENT_SIGNING_KEY") ?? "";
            string siguiente = leer("BARBERUP_QSTASH_NEXT_SIGNING_KEY") ?? "";
            string modo = leer("BARBERUP_JOB_MODE") ?? "verificar";
            if (modo != "verificar" && modo != "procesar")
                throw new ConfigurationErrorsException("El modo del programador no es valido.");
            if (!ClaveValida(actual) || !ClaveValida(siguiente)
                || !Uri.TryCreate(leer("BARBERUP_JOB_URL"), UriKind.Absolute, out var destino)
                || destino.Scheme != Uri.UriSchemeHttps || destino.IsLoopback || !destino.IsDefaultPort
                || destino.UserInfo.Length != 0 || destino.Query.Length != 0 || destino.Fragment.Length != 0
                || !destino.AbsolutePath.EndsWith("/ProcesarAvisos.ashx", StringComparison.Ordinal))
                throw new ConfigurationErrorsException("La configuracion del programador no esta completa.");
            return new ConfiguracionProgramadorAvisos { Destino = destino, ClaveActual = actual, ClaveSiguiente = siguiente, ProcesarEnvios = modo == "procesar" };
        }

        private static bool ClaveValida(string valor)
        {
            if (valor.Length > 512 || Encoding.UTF8.GetByteCount(valor) < 32) return false;
            foreach (char c in valor) if (char.IsWhiteSpace(c) || char.IsControl(c)) return false;
            return true;
        }
    }
}
