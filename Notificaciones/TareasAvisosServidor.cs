using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Datos;

namespace Notificaciones
{
    public static class TareasAvisosServidor
    {
        public static IReadOnlyList<TareaAvisoProgramado> Crear(Func<string, string?>? leer = null)
        {
            // En el servidor no se consultan las variables privadas del usuario de desarrollo.
            leer = leer ?? Environment.GetEnvironmentVariable;
            var tareas = new List<TareaAvisoProgramado>();
            if (string.Equals(leer("BARBERUP_MAIL_ENABLED"), "true", StringComparison.OrdinalIgnoreCase))
            {
                tareas.Add(new TareaAvisoProgramado("recuperacion", seguir =>
                {
                    var configuracion = ConfiguracionCorreo.Cargar(leer);
                    int aceptados = new ProcesadorCorreos(configuracion, new EnviadorSmtp(configuracion, 10000)).Procesar(3, seguir);
                    return Task.FromResult(aceptados);
                }));
                tareas.Add(new TareaAvisoProgramado("recordatorios", seguir =>
                {
                    var configuracion = ConfiguracionCorreo.Cargar(leer);
                    int aceptados = new ProcesadorRecordatorios(configuracion, new EnviadorSmtp(configuracion, 10000)).Procesar(3, seguir);
                    return Task.FromResult(aceptados);
                }));
            }

            string lista = leer("BARBERUP_JOB_WHATSAPP_IDS") ?? "";
            bool listaInvalida = lista.Length > 240;
            var ids = new HashSet<int>();
            if (!listaInvalida && !string.IsNullOrWhiteSpace(lista))
                foreach (string valor in lista.Split(','))
                {
                    if (!int.TryParse(valor.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int id) || id <= 0 || ids.Count >= 20)
                    { listaInvalida = true; break; }
                    ids.Add(id);
                }
            if (listaInvalida)
            {
                // Una configuracion erronea de WhatsApp no impide procesar el correo.
                tareas.Add(new TareaAvisoProgramado("configuracion-whatsapp", _ =>
                    throw new ConfigurationErrorsException("La lista de locales del programador no es valida.")));
                return tareas;
            }
            foreach (int id in ids.OrderBy(i => i))
            {
                string prefijo = "BARBERUP_WHATSAPP_" + id.ToString(CultureInfo.InvariantCulture) + "_";
                if (!string.Equals(leer(prefijo + "ENABLED"), "true", StringComparison.OrdinalIgnoreCase)) continue;
                tareas.Add(new TareaAvisoProgramado("whatsapp:" + id.ToString(CultureInfo.InvariantCulture), async seguir =>
                {
                    var configuracion = ConfiguracionRecordatoriosWhatsApp.Cargar(id, leer);
                    if (new BarberiaDatos().BuscarActivaPorId(id) == null) return 0;
                    using (var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
                        { Timeout = TimeSpan.FromSeconds(15) })
                    {
                        var enviador = new EnviadorRecordatorioMeta(id, configuracion, http);
                        return await new ProcesadorRecordatoriosWhatsApp(id, enviador).ProcesarAsync(3, seguir).ConfigureAwait(false);
                    }
                }));
            }
            return tareas;
        }
    }
}
