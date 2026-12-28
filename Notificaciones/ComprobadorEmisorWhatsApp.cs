using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Dominio;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Notificaciones
{
    public sealed class ResultadoComprobacionWhatsApp
    {
        public bool AccesoConfirmado { get; internal set; }
        public string NumeroVisible { get; internal set; } = "";
        public int CodigoHttp { get; internal set; }
        public int? CodigoMeta { get; internal set; }
    }

    public sealed class ComprobadorEmisorWhatsApp
    {
        private readonly HttpClient cliente;
        public ComprobadorEmisorWhatsApp(HttpClient cliente) { this.cliente = cliente ?? throw new ArgumentNullException(nameof(cliente)); }

        public async Task<ResultadoComprobacionWhatsApp> ComprobarAsync(int barberiaId, ConfiguracionRecordatoriosWhatsApp configuracion)
        {
            if (configuracion == null || barberiaId <= 0 || configuracion.BarberiaId != barberiaId)
                throw new ArgumentException("La configuración no corresponde a esta barbería.");
            string url = "https://graph.facebook.com/" + configuracion.VersionApi + "/" + configuracion.IdNumeroTelefono
                + "?fields=id,display_phone_number";
            using (var solicitud = new HttpRequestMessage(HttpMethod.Get, url))
            {
                solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", configuracion.TokenAcceso);
                using (var respuesta = await cliente.SendAsync(solicitud))
                {
                    var resultado = new ResultadoComprobacionWhatsApp { CodigoHttp = (int)respuesta.StatusCode };
                    try
                    {
                        var datos = JObject.Parse(await respuesta.Content.ReadAsStringAsync());
                        if (!respuesta.IsSuccessStatusCode)
                        {
                            if (datos["error"]?["code"]?.Type == JTokenType.Integer
                                && int.TryParse(datos["error"]!["code"]!.ToString(), out int codigo)) resultado.CodigoMeta = codigo;
                            return resultado;
                        }
                        if (datos["id"]?.Type != JTokenType.String || (string?)datos["id"] != configuracion.IdNumeroTelefono
                            || datos["display_phone_number"]?.Type != JTokenType.String) return resultado;
                        resultado.NumeroVisible = ReglasPreferenciaWhatsApp.NormalizarTelefono((string)datos["display_phone_number"]!);
                        resultado.AccesoConfirmado = true;
                    }
                    catch (JsonException) { }
                    catch (ArgumentException) { }
                    return resultado;
                }
            }
        }
    }
}
