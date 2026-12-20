using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using Newtonsoft.Json;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;

namespace Notificaciones
{
    public class EnviadorWhatsApp
    {
        private readonly ConfiguracionWhatsApp configuracion;
        private readonly HttpClient clienteHttp;

        public EnviadorWhatsApp(
            ConfiguracionWhatsApp configuracion,
            HttpClient clienteHttp)
        {
            this.configuracion = configuracion;
            this.clienteHttp = clienteHttp;
        }

        public async Task<string> EnviarPlantillaAsync(
    int barberiaId,
    string destinatario,
    string nombrePlantilla,
    string idioma,
    string[] valores)
        {
            ValidarBarberia(barberiaId);
            ValidarConfiguracion();

            using (HttpRequestMessage solicitud =
                CrearSolicitudPlantilla(
                    destinatario, nombrePlantilla, idioma, valores))
            {
                return await EnviarSolicitudAsync(solicitud);
            }
        }

        private HttpRequestMessage CrearSolicitud()
        {
            string url =
                $"https://graph.facebook.com/{configuracion.VersionApi}/{configuracion.IdNumeroTelefono}/messages";

            var solicitud = new HttpRequestMessage(HttpMethod.Post, url);

            solicitud.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", configuracion.TokenAcceso);

            return solicitud;
        }


        private StringContent CreadorContenidoJson(object datos) // convertir datos de C# en contenido JSON para una petición.
        {
            string json = JsonConvert.SerializeObject(datos);

            return new StringContent(json, Encoding.UTF8, "application/json");

        }

        private object CrearDatosMensaje(string destinatario, object plantilla)
        {
            return new
            {
                messaging_product = "whatsapp",
                to = destinatario,
                type = "template",
                template = plantilla
            };
        }

        private object CrearPlantilla(
    string nombrePlantilla,
    string idioma,
    object[] componentes)
        {
            return new
            {
                name = nombrePlantilla,
                language = new { code = idioma },
                components = componentes
            };
        }

        private object CrearComponenteCuerpo(string[] valores)
        {
            var parametros = new List<object>();

            foreach (string valor in valores)
            {
                parametros.Add(new { type = "text", text = valor });
            }

            return new
            {
                type = "body",
                parameters = parametros
            };
        }

        private HttpRequestMessage CrearSolicitudPlantilla(
    string destinatario,
    string nombrePlantilla,
    string idioma,
    string[] valores)
        {
            object cuerpo = CrearComponenteCuerpo(valores);
            object[] componentes = { cuerpo };

            object plantilla =
                CrearPlantilla(nombrePlantilla, idioma, componentes);

            object datos = CrearDatosMensaje(destinatario, plantilla);

            HttpRequestMessage solicitud = CrearSolicitud();
            solicitud.Content = CreadorContenidoJson(datos);

            return solicitud;
        }

        private void ValidarBarberia(int barberiaId)
        {
            if (barberiaId <= 0 ||
                configuracion.BarberiaId != barberiaId)
            {
                throw new InvalidOperationException(
                    "La configuración de WhatsApp no corresponde a esta barbería.");
            }
        }

        private void ValidarConfiguracion()
        {
            if (string.IsNullOrWhiteSpace(configuracion.IdNumeroTelefono) ||
                string.IsNullOrWhiteSpace(configuracion.TokenAcceso) ||
                string.IsNullOrWhiteSpace(configuracion.VersionApi))
            {
                throw new InvalidOperationException(
                    "La configuración de WhatsApp está incompleta.");
            }
        }

        private async Task<string> EnviarSolicitudAsync(
    HttpRequestMessage solicitud)
        {
            using (HttpResponseMessage respuesta =
                await clienteHttp.SendAsync(solicitud))
            {
                respuesta.EnsureSuccessStatusCode();

                return await respuesta.Content.ReadAsStringAsync();
            }
        }

    }
}