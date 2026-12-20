using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Notificaciones;
using System.IO;
using Herramientas.WhatsApp;
using Dominio;

namespace Pruebas.WhatsAppSimulado
{
    internal static partial class Program
    {
        private static int comprobaciones;
        private static readonly string[] Valores = { "Ana \"Prueba\" \\ salón", "mañana", "18:00" };

        private static async Task<int> Main()
        {
            try
            {
                await ProbarContratoHttp();
                await ProbarPlantillaRecordatorio();
                await ProbarBarberiasRechazadas();
                await ProbarConfiguracionesIncompletas();
                await ProbarErrorHttp();
                await ProbarFalloDeTransporte();
                await ProbarConcurrencia();
                await ProbarConsolaPrivada();
                await ProbarEmisoresPrivados();
                Console.WriteLine("RESULTADO: " + comprobaciones + " comprobaciones correctas. Sin conexión a Meta.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FALLO: " + ex.GetType().Name + ": " + ex.Message);
                return 1;
            }
        }

        private static async Task ProbarContratoHttp()
        {
            var transporte = new TransporteSimulado();
            using var cliente = new HttpClient(transporte);
            var configuracion = ConfiguracionFicticia(1);
            var enviador = new EnviadorWhatsApp(configuracion, cliente);

            string respuesta = await enviador.EnviarPlantillaAsync(
                1, TelefonoFicticio(1), "plantilla_prueba", "es_AR", Valores);

            SolicitudCapturada solicitud = transporte.Solicitudes.Single();
            Comprobar(solicitud.Metodo == "POST", "La petición usa POST");
            Comprobar(solicitud.Url == "https://graph.facebook.com/v25.0/" + configuracion.IdNumeroTelefono + "/messages",
                "La URL usa el identificador del emisor configurado");
            Comprobar(solicitud.Esquema == "Bearer" && solicitud.Token == configuracion.TokenAcceso,
                "La autorización pertenece a la petición");
            Comprobar(solicitud.TipoContenido == "application/json" &&
                string.Equals(solicitud.Codificacion, "utf-8", StringComparison.OrdinalIgnoreCase),
                "El cuerpo declara JSON y UTF-8");

            var datos = JObject.Parse(solicitud.Json);
            Comprobar((string?)datos["messaging_product"] == "whatsapp" && (string?)datos["type"] == "template",
                "El cuerpo identifica un mensaje de plantilla de WhatsApp");
            Comprobar((string?)datos["to"] == TelefonoFicticio(1), "El destinatario se conserva");
            Comprobar((string?)datos["template"]?["name"] == "plantilla_prueba" &&
                (string?)datos["template"]?["language"]?["code"] == "es_AR",
                "La plantilla conserva su nombre e idioma");

            var componente = datos["template"]?["components"]?.Single();
            var parametros = componente?["parameters"] as JArray;
            Comprobar((string?)componente?["type"] == "body" && parametros != null &&
                parametros.Select(p => (string?)p["text"]).SequenceEqual(Valores) &&
                parametros.All(p => (string?)p["type"] == "text"),
                "Las variables mantienen orden, comillas, barras y caracteres acentuados");
            Comprobar(!solicitud.Json.Contains(configuracion.TokenAcceso) && datos["TokenAcceso"] == null,
                "El token no se incluye en el cuerpo JSON");
            Comprobar((string?)JObject.Parse(respuesta)["messages"]?[0]?["id"] == "wamid.simulado-1",
                "Se devuelve el cuerpo de la respuesta simulada");
            Comprobar(transporte.Respuestas.All(r => r.Liberado), "Se liberan los recursos de la respuesta exitosa");
        }

        private static async Task ProbarPlantillaRecordatorio()
        {
            var transporte = new TransporteSimulado();
            using var cliente = new HttpClient(transporte);
            var enviador = new EnviadorWhatsApp(ConfiguracionFicticia(1), cliente);
            var turno = new RecordatorioTurnoPendiente
            {
                BarberiaId = 1,
                Cliente = "Ana \"Prueba\"",
                NombreLocal = "Barbería de ejemplo",
                FechaHoraLocal = new DateTime(2026, 12, 22, 18, 5, 0),
                Servicio = "Corte de pelo",
                Barbero = "Martín",
                Email = "dato-no-necesario@example.invalid",
                Slug = "slug-no-necesario-para-el-cuerpo"
            };
            CultureInfo culturaAnterior = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                await enviador.EnviarPlantillaAsync(1, TelefonoFicticio(1),
                    PlantillaRecordatorioWhatsApp.Nombre, PlantillaRecordatorioWhatsApp.Idioma,
                    PlantillaRecordatorioWhatsApp.CrearValores(1, turno));
            }
            finally { CultureInfo.CurrentCulture = culturaAnterior; }

            var solicitud = transporte.Solicitudes.Single();
            var datos = JObject.Parse(solicitud.Json);
            Comprobar((string?)datos["template"]?["name"] == "barberup_recordatorio_turno_v1" &&
                (string?)datos["template"]?["language"]?["code"] == "es_AR",
                "El recordatorio usa el nombre preparado y el idioma español de Argentina");
            string[] esperados = { "Ana \"Prueba\"", "Barbería de ejemplo", "22 de diciembre de 2026",
                "18:05", "Corte de pelo", "Martín" };
            Comprobar(datos["template"]!["components"]![0]!["parameters"]!
                .Select(p => (string?)p["text"]).SequenceEqual(esperados),
                "Los seis parámetros respetan la plantilla y la hora local aunque el proceso use otra cultura");
            Comprobar(!solicitud.Json.Contains(turno.Email) && !solicitud.Json.Contains(turno.Slug),
                "El cuerpo del recordatorio no incluye el correo ni otros datos innecesarios");

            var segundoTurno = new RecordatorioTurnoPendiente
            {
                BarberiaId = 2, Cliente = "Lucía", NombreLocal = "Otro local ficticio",
                FechaHoraLocal = new DateTime(2026, 12, 23, 9, 30, 0),
                Servicio = "Corte de barba", Barbero = "Pedro"
            };
            var segundoEnviador = new EnviadorWhatsApp(ConfiguracionFicticia(2), cliente);
            await segundoEnviador.EnviarPlantillaAsync(2, TelefonoFicticio(2),
                PlantillaRecordatorioWhatsApp.Nombre, PlantillaRecordatorioWhatsApp.Idioma,
                PlantillaRecordatorioWhatsApp.CrearValores(2, segundoTurno));
            var segundaSolicitud = transporte.Solicitudes.Last();
            var segundoJson = JObject.Parse(segundaSolicitud.Json);
            string[] segundosEsperados = { "Lucía", "Otro local ficticio", "23 de diciembre de 2026",
                "09:30", "Corte de barba", "Pedro" };
            Comprobar(segundaSolicitud.Token == ConfiguracionFicticia(2).TokenAcceso &&
                (string?)segundoJson["to"] == TelefonoFicticio(2) &&
                segundoJson["template"]!["components"]![0]!["parameters"]!
                    .Select(p => (string?)p["text"]).SequenceEqual(segundosEsperados),
                "Un segundo local conserva su destinatario, credenciales y seis datos propios");

            await EsperarError<InvalidOperationException>(() => enviador.EnviarPlantillaAsync(
                1, TelefonoFicticio(1), PlantillaRecordatorioWhatsApp.Nombre, PlantillaRecordatorioWhatsApp.Idioma,
                PlantillaRecordatorioWhatsApp.CrearValores(1, segundoTurno)));
            Comprobar(transporte.Solicitudes.Count == 2,
                "El recordatorio de otra barbería se rechaza antes de construir su envío HTTP");

            turno.Servicio = "   ";
            await EsperarError<ArgumentException>(() => enviador.EnviarPlantillaAsync(
                1, TelefonoFicticio(1), PlantillaRecordatorioWhatsApp.Nombre, PlantillaRecordatorioWhatsApp.Idioma,
                PlantillaRecordatorioWhatsApp.CrearValores(1, turno)));
            Comprobar(transporte.Solicitudes.Count == 2,
                "Una reserva incompleta no produce un recordatorio HTTP con campos vacíos");
            turno.Servicio = "Corte de pelo";
            turno.FechaHoraLocal = new DateTime(2026, 12, 22, 21, 5, 0, DateTimeKind.Utc);
            await EsperarError<ArgumentException>(() => enviador.EnviarPlantillaAsync(
                1, TelefonoFicticio(1), PlantillaRecordatorioWhatsApp.Nombre, PlantillaRecordatorioWhatsApp.Idioma,
                PlantillaRecordatorioWhatsApp.CrearValores(1, turno)));
            Comprobar(transporte.Solicitudes.Count == 2,
                "Una fecha UTC no se presenta por error como hora argentina en el recordatorio");
        }

        private static async Task ProbarBarberiasRechazadas()
        {
            var transporte = new TransporteSimulado();
            using var cliente = new HttpClient(transporte);
            var enviador = new EnviadorWhatsApp(ConfiguracionFicticia(1), cliente);
            foreach (int barberia in new[] { 2, 0, -1 })
            {
                await EsperarError<InvalidOperationException>(() => enviador.EnviarPlantillaAsync(
                    barberia, TelefonoFicticio(1), "plantilla_prueba", "es_AR", Valores));
                Comprobar(transporte.Solicitudes.IsEmpty, "Se rechaza barbería " + barberia + " antes de llamar al transporte");
            }
        }

        private static async Task ProbarConfiguracionesIncompletas()
        {
            var campos = new[] { "IdNumeroTelefono", "TokenAcceso", "VersionApi" };
            foreach (string campo in campos)
            {
                foreach (string? vacio in new string?[] { null, "", "   " })
                {
                    var configuracion = ConfiguracionFicticia(1);
                    typeof(ConfiguracionWhatsApp).GetProperty(campo)!.SetValue(configuracion, vacio);
                    var transporte = new TransporteSimulado();
                    using var cliente = new HttpClient(transporte);
                    var enviador = new EnviadorWhatsApp(configuracion, cliente);
                    await EsperarError<InvalidOperationException>(() => enviador.EnviarPlantillaAsync(
                        1, TelefonoFicticio(1), "plantilla_prueba", "es_AR", Valores));
                    string caso = vacio == null ? "nulo" : vacio.Length == 0 ? "vacío" : "con espacios";
                    Comprobar(transporte.Solicitudes.IsEmpty, "Se rechaza " + campo + " " + caso + " antes del transporte");
                }
            }
        }

        private static async Task ProbarErrorHttp()
        {
            var transporte = new TransporteSimulado { Estado = HttpStatusCode.BadRequest };
            using var cliente = new HttpClient(transporte);
            var enviador = new EnviadorWhatsApp(ConfiguracionFicticia(1), cliente);
            await EsperarError<HttpRequestException>(() => enviador.EnviarPlantillaAsync(
                1, TelefonoFicticio(1), "plantilla_prueba", "es_AR", Valores));
            Comprobar(transporte.Solicitudes.Count == 1, "Un error HTTP se propaga sin reenvíos automáticos");
            Comprobar(transporte.Respuestas.Count == 1 && transporte.Respuestas.All(r => r.Liberado),
                "Se liberan los recursos aunque Meta devuelva un error HTTP simulado");
        }

        private static async Task ProbarFalloDeTransporte()
        {
            var transporte = new TransporteSimulado { Fallar = true };
            using var cliente = new HttpClient(transporte);
            var enviador = new EnviadorWhatsApp(ConfiguracionFicticia(1), cliente);
            await EsperarError<HttpRequestException>(() => enviador.EnviarPlantillaAsync(
                1, TelefonoFicticio(1), "plantilla_prueba", "es_AR", Valores));
            Comprobar(transporte.Solicitudes.Count == 1, "Un fallo del transporte se propaga sin ocultarlo ni repetir el envío");
        }

        private static async Task ProbarConcurrencia()
        {
            var transporte = new TransporteSimulado();
            using var cliente = new HttpClient(transporte);
            var uno = new EnviadorWhatsApp(ConfiguracionFicticia(1), cliente);
            var dos = new EnviadorWhatsApp(ConfiguracionFicticia(2), cliente);
            var tareas = Enumerable.Range(0, 16).Select(i =>
            {
                int barberia = i % 2 + 1;
                var enviador = barberia == 1 ? uno : dos;
                return enviador.EnviarPlantillaAsync(barberia, TelefonoFicticio(barberia),
                    "plantilla_prueba_" + barberia, "es_AR", new[] { "Local " + barberia });
            }).ToArray();
            string[] respuestas = await Task.WhenAll(tareas);

            Comprobar(transporte.Solicitudes.Count == 16 && respuestas.Length == 16,
                "Se completan 16 envíos simulados concurrentes usando un HttpClient compartido");
            Comprobar(transporte.Solicitudes.All(s => CorrespondeALocal(s, 1) || CorrespondeALocal(s, 2)),
                "Cada petición conserva emisor, destinatario, token, plantilla y valores de su barbería");
            Comprobar(cliente.DefaultRequestHeaders.Authorization == null,
                "El token no se guarda en las cabeceras generales del HttpClient compartido");
            Comprobar(respuestas.Select(r => (string?)JObject.Parse(r)["messages"]?[0]?["id"]).Distinct().Count() == 16,
                "Cada llamada devuelve su propia respuesta simulada");
        }

        private static bool CorrespondeALocal(SolicitudCapturada solicitud, int barberia)
        {
            var configuracion = ConfiguracionFicticia(barberia);
            var datos = JObject.Parse(solicitud.Json);
            return solicitud.Url == "https://graph.facebook.com/v25.0/" + configuracion.IdNumeroTelefono + "/messages"
                && solicitud.Esquema == "Bearer" && solicitud.Token == configuracion.TokenAcceso
                && (string?)datos["to"] == TelefonoFicticio(barberia)
                && (string?)datos["template"]?["name"] == "plantilla_prueba_" + barberia
                && (string?)datos["template"]?["components"]?[0]?["parameters"]?[0]?["text"] == "Local " + barberia;
        }

        private static async Task ProbarConsolaPrivada()
        {
            string tokenFicticio = "token-ficticio-" + new string('x', 600);
            var transporte = new TransporteSimulado();
            var salida = new StringWriter();
            int conexiones = 0;
            int codigo = await PruebaInteractiva.EjecutarAsync(new StringReader(GuionConsola("ENVIAR")), salida,
                () => tokenFicticio, () => { conexiones++; return new ConexionPrueba(transporte); }, true);
            Comprobar(codigo == 0 && conexiones == 1 && transporte.Solicitudes.Count == 1,
                "La consola envía una sola petición después de confirmar ENVIAR");
            Comprobar(transporte.Solicitudes.Single().Token == tokenFicticio,
                "La consola conserva un token ficticio de más de 600 caracteres sin truncarlo");
            Comprobar(!salida.ToString().Contains(tokenFicticio) && salida.ToString().Contains("SIMULACIÓN CORRECTA"),
                "La consola oculta el token y distingue la aceptación simulada");

            int canceladas = 0;
            var salidaCancelada = new StringWriter();
            int cancelado = await PruebaInteractiva.EjecutarAsync(new StringReader(GuionConsola("")), salidaCancelada,
                () => tokenFicticio, () => { canceladas++; return new ConexionPrueba(new TransporteSimulado()); }, true);
            Comprobar(cancelado == 2 && canceladas == 0,
                "Cancelar la confirmación impide crear la conexión HTTP");
            Comprobar(!salidaCancelada.ToString().Contains(tokenFicticio), "Cancelar tampoco revela el token");

            int lecturasToken = 0, conexionesInvalidas = 0;
            int incompleto = await PruebaInteractiva.EjecutarAsync(new StringReader("1\n../emisor-invalido\n"), new StringWriter(),
                () => { lecturasToken++; return tokenFicticio; },
                () => { conexionesInvalidas++; return new ConexionPrueba(new TransporteSimulado()); }, true);
            Comprobar(incompleto == 2 && lecturasToken == 0 && conexionesInvalidas == 0,
                "Un emisor inválido se rechaza antes de pedir el token o crear la conexión");

            var salidaError = new StringWriter();
            var transporteError = new TransporteSimulado { Estado = HttpStatusCode.Unauthorized, CodigoError = 190 };
            int error = await PruebaInteractiva.EjecutarAsync(new StringReader(GuionConsola("ENVIAR")), salidaError,
                () => tokenFicticio, () => new ConexionPrueba(transporteError), true);
            Comprobar(error == 1 && transporteError.Solicitudes.Count == 1 &&
                salidaError.ToString().Contains("HTTP 401") && salidaError.ToString().Contains("190"),
                "La consola informa el estado HTTP y el código numérico de Meta sin reenvíos");
            Comprobar(!salidaError.ToString().Contains(tokenFicticio), "Un rechazo HTTP tampoco revela el token");
        }

        private static string GuionConsola(string confirmacion) => string.Join(Environment.NewLine, new[]
        {
            "1", "1000000000000001", "v25.0", "+54 (9) 11-0000-0001", "plantilla_prueba", "es_AR", "3",
            "Ana", "mañana", "18:00", confirmacion, ""
        });

        private static ConfiguracionWhatsApp ConfiguracionFicticia(int barberia) => new ConfiguracionWhatsApp
        {
            BarberiaId = barberia,
            IdNumeroTelefono = "100000000000000" + barberia.ToString(CultureInfo.InvariantCulture),
            TokenAcceso = "token-ficticio-barberia-" + barberia,
            VersionApi = "v25.0"
        };

        private static string TelefonoFicticio(int barberia) => "549110000000" + barberia;

        private static async Task EsperarError<T>(Func<Task> accion) where T : Exception
        {
            try { await accion(); }
            catch (T) { return; }
            throw new InvalidOperationException("Se esperaba " + typeof(T).Name + " y la operación continuó.");
        }

        private static void Comprobar(bool condicion, string nombre)
        {
            if (!condicion) throw new InvalidOperationException(nombre);
            comprobaciones++;
            Console.WriteLine("OK: " + nombre);
        }
    }

    internal sealed class SolicitudCapturada
    {
        public string Metodo = "";
        public string Url = "";
        public string Esquema = "";
        public string Token = "";
        public string TipoContenido = "";
        public string Codificacion = "";
        public string Json = "";
    }

    internal sealed class TransporteSimulado : HttpMessageHandler
    {
        private int secuencia;
        public readonly ConcurrentQueue<SolicitudCapturada> Solicitudes = new ConcurrentQueue<SolicitudCapturada>();
        public readonly ConcurrentBag<ContenidoRespuestaSimulada> Respuestas = new ConcurrentBag<ContenidoRespuestaSimulada>();
        public HttpStatusCode Estado = HttpStatusCode.OK;
        public bool Fallar;
        public int? CodigoError;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int numero = Interlocked.Increment(ref secuencia);
            Solicitudes.Enqueue(new SolicitudCapturada
            {
                Metodo = solicitud.Method.Method,
                Url = solicitud.RequestUri!.AbsoluteUri,
                Esquema = solicitud.Headers.Authorization?.Scheme ?? "",
                Token = solicitud.Headers.Authorization?.Parameter ?? "",
                TipoContenido = solicitud.Content?.Headers.ContentType?.MediaType ?? "",
                Codificacion = solicitud.Content?.Headers.ContentType?.CharSet ?? "",
                Json = solicitud.Content == null ? "" : await solicitud.Content.ReadAsStringAsync()
            });

            // No existe un transporte de red interno. La respuesta se fabrica en memoria.
            await Task.Yield();
            if (Fallar) throw new HttpRequestException("Fallo de transporte simulado.");
            string json = Estado == HttpStatusCode.OK
                ? JsonConvert.SerializeObject(new { messages = new[] { new { id = "wamid.simulado-" + numero } } })
                : JsonConvert.SerializeObject(new { error = new { message = "Error HTTP simulado.", code = CodigoError } });
            var contenido = new ContenidoRespuestaSimulada(json);
            Respuestas.Add(contenido);
            return new HttpResponseMessage(Estado) { Content = contenido };
        }
    }

    internal sealed class ContenidoRespuestaSimulada : StringContent
    {
        public bool Liberado { get; private set; }
        public ContenidoRespuestaSimulada(string json) : base(json, Encoding.UTF8, "application/json") { }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Liberado = true;
            base.Dispose(disposing);
        }
    }
}
