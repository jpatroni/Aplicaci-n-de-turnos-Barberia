using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Notificaciones;

[assembly: InternalsVisibleTo("WhatsAppSimulado")]

namespace Herramientas.WhatsApp
{
    internal static class Program
    {
        private static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length == 1 && (args[0] == "--configurar-emisor" || args[0] == "--revisar-emisor"))
            {
                if (Console.IsInputRedirected) return 2;
                Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", "Server=.\\SQLEXPRESS;Database=BarberiaDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;");
                return await ConfigurarEmisor.EjecutarAsync(args[0] == "--revisar-emisor", Console.In, Console.Out,
                    LeerTokenPrivado, () => new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(30) },
                    id => new Datos.BarberiaDatos().BuscarActivaPorId(id)?.Nombre, AlmacenEmisorPrivado.DelUsuario());
            }
            if (args.Length == 1 && args[0] == "--simular")
            {
                string guion = string.Join(Environment.NewLine, new[]
                {
                    "1", "1000000000000001", "v25.0", "5491100000001", "plantilla_prueba", "es_AR", "3",
                    "Ana", "mañana", "18:00", "ENVIAR", ""
                });
                return await PruebaInteractiva.EjecutarAsync(new StringReader(guion), Console.Out,
                    () => "token-ficticio-" + new string('x', 600),
                    () => new ConexionPrueba(new TransporteDemo()), true);
            }
            if (args.Length != 0 || Console.IsInputRedirected)
            {
                Console.Error.WriteLine("Abrí ProbarWhatsApp.cmd para la prueba privada interactiva.");
                Console.Error.WriteLine("Para ensayar sin conexión: BarberUP.WhatsApp.Prueba.exe --simular");
                return 2;
            }
            return await PruebaInteractiva.EjecutarAsync(Console.In, Console.Out, LeerTokenPrivado,
                () => new ConexionPrueba(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }));
        }

        private static string LeerTokenPrivado()
        {
            var texto = new StringBuilder();
            while (true)
            {
                ConsoleKeyInfo tecla = Console.ReadKey(true);
                if (tecla.Key == ConsoleKey.Escape) throw new OperationCanceledException();
                if (tecla.Key == ConsoleKey.Enter) return texto.ToString().Trim();
                if (tecla.Key == ConsoleKey.Backspace)
                {
                    if (texto.Length > 0) texto.Length--;
                }
                else if (!char.IsControl(tecla.KeyChar)) texto.Append(tecla.KeyChar);
            }
        }

        private sealed class TransporteDemo : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken cancelacion)
            {
                cancelacion.ThrowIfCancellationRequested();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"messages\":[{\"id\":\"wamid.simulado\"}]}", Encoding.UTF8, "application/json")
                });
            }
        }
    }

    internal static class PruebaInteractiva
    {
        internal static async Task<int> EjecutarAsync(TextReader entrada, TextWriter salida,
            Func<string> leerToken, Func<ConexionPrueba> crearConexion, bool simulado = false)
        {
            try
            {
                salida.WriteLine(simulado ? "MODO SIMULADO: no hay conexión a Meta." : "Prueba manual de WhatsApp desde C#.");
                salida.WriteLine("Se preparará un mensaje para tu teléfono de prueba validado en Meta.");
                salida.WriteLine("La configuración y el token se mantienen en memoria durante esta ejecución.");
                salida.WriteLine("Usá una plantilla con variables de texto posicionales en el cuerpo.");

                DatosPrueba datos = LeerDatos(entrada, salida);
                salida.Write("Token de acceso (pegalo aquí; no se muestra; Escape cancela): ");
                datos.Configuracion.TokenAcceso = leerToken();
                salida.WriteLine();
                if (string.IsNullOrWhiteSpace(datos.Configuracion.TokenAcceso))
                {
                    salida.WriteLine("El token quedó vacío. Volvé a abrir la herramienta para intentarlo nuevamente.");
                    return 2;
                }

                MostrarResumen(datos, salida);
                salida.Write("Para enviar UN mensaje de prueba a ese destinatario, escribí ENVIAR; Enter cancela: ");
                if (!string.Equals(entrada.ReadLine()?.Trim(), "ENVIAR", StringComparison.OrdinalIgnoreCase))
                {
                    salida.WriteLine("Cancelado antes de crear la conexión HTTP.");
                    return 2;
                }
                return await EnviarAsync(datos, salida, crearConexion, simulado);
            }
            catch (OperationCanceledException)
            {
                salida.WriteLine();
                salida.WriteLine("Prueba cancelada durante la carga de datos.");
                return 2;
            }
            catch (Exception ex)
            {
                // Los mensajes de excepciones de cabeceras HTTP pueden contener el token.
                salida.WriteLine("No se completó la prueba (" + ex.GetType().Name + "). No se mostrarán datos privados.");
                return 1;
            }
        }

        private static DatosPrueba LeerDatos(TextReader entrada, TextWriter salida)
        {
            string barberia = Pedir(entrada, salida, "ID de barbería para esta prueba local", "1",
                s => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n > 0);
            string emisor = Pedir(entrada, salida, "Phone Number ID del NÚMERO DE PRUEBA de Meta", "", SoloDigitos);
            string version = Pedir(entrada, salida, "Versión de API que muestra Meta (por ejemplo v25.0)", "",
                s => Regex.IsMatch(s, @"^v[0-9]+\.[0-9]+$"));
            string telefono = Pedir(entrada, salida, "Tu WhatsApp destinatario, con código de país", "", EsTelefonoInternacional);
            string plantilla = Pedir(entrada, salida, "Nombre exacto de la plantilla",
                "jaspers_market_order_confirmation_v1", s => Regex.IsMatch(s, @"^[a-z0-9_]{1,512}$"));
            string idioma = Pedir(entrada, salida, "Código de idioma de esa plantilla", "en_US",
                s => Regex.IsMatch(s, @"^[a-z]{2,3}(?:_[A-Z]{2})?$"));
            string cantidad = Pedir(entrada, salida, "Cantidad de variables de texto del cuerpo (1 a 20)", "3",
                s => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n >= 1 && n <= 20);
            int total = int.Parse(cantidad, CultureInfo.InvariantCulture);
            string[] ejemplos = { "Prueba BarberUP", "PRUEBA-001", "Fecha de prueba" };
            var valores = new string[total];
            for (int i = 0; i < total; i++)
                valores[i] = Pedir(entrada, salida, "Valor de {{" + (i + 1) + "}}",
                    i < ejemplos.Length ? ejemplos[i] : "", s => !string.IsNullOrWhiteSpace(s));

            return new DatosPrueba
            {
                Configuracion = new ConfiguracionWhatsApp
                {
                    BarberiaId = int.Parse(barberia, CultureInfo.InvariantCulture),
                    IdNumeroTelefono = emisor,
                    VersionApi = version
                },
                Destinatario = new string(telefono.Where(c => c >= '0' && c <= '9').ToArray()),
                NombrePlantilla = plantilla,
                Idioma = idioma,
                Valores = valores
            };
        }

        private static string Pedir(TextReader entrada, TextWriter salida, string nombre, string defecto, Func<string, bool> valido)
        {
            while (true)
            {
                salida.Write(nombre + (defecto.Length > 0 ? " [" + defecto + "]" : "") + ": ");
                string? linea = entrada.ReadLine();
                if (linea == null) throw new OperationCanceledException();
                string valor = string.IsNullOrWhiteSpace(linea) ? defecto : linea.Trim();
                if (valido(valor)) return valor;
                salida.WriteLine("Ese dato no tiene el formato esperado. Revisalo y volvé a ingresarlo.");
            }
        }

        private static bool SoloDigitos(string valor) => valor.Length > 0 && valor.All(c => c >= '0' && c <= '9');

        private static bool EsTelefonoInternacional(string valor)
        {
            if (!Regex.IsMatch(valor, @"^\+?[0-9 ()-]+$")) return false;
            string digitos = new string(valor.Where(c => c >= '0' && c <= '9').ToArray());
            return digitos.Length >= 7 && digitos.Length <= 15 && digitos[0] != '0';
        }

        private static void MostrarResumen(DatosPrueba datos, TextWriter salida)
        {
            salida.WriteLine();
            salida.WriteLine("REVISÁ LA PRUEBA ANTES DE ENVIAR");
            salida.WriteLine("Barbería local: " + datos.Configuracion.BarberiaId);
            salida.WriteLine("Phone Number ID emisor: " + datos.Configuracion.IdNumeroTelefono);
            salida.WriteLine("Versión de API: " + datos.Configuracion.VersionApi);
            salida.WriteLine("Destinatario: " + datos.Destinatario);
            salida.WriteLine("Plantilla: " + datos.NombrePlantilla + " / " + datos.Idioma);
            for (int i = 0; i < datos.Valores.Length; i++) salida.WriteLine("{{" + (i + 1) + "}}: " + datos.Valores[i]);
            salida.WriteLine("Token: cargado de forma privada; no se guarda en archivos ni variables de Windows.");
        }

        private static async Task<int> EnviarAsync(DatosPrueba datos, TextWriter salida,
            Func<ConexionPrueba> crearConexion, bool simulado)
        {
            using (ConexionPrueba conexion = crearConexion())
            {
                try
                {
                    var enviador = new EnviadorWhatsApp(datos.Configuracion, conexion.Cliente);
                    string respuesta = await enviador.EnviarPlantillaAsync(datos.Configuracion.BarberiaId,
                        datos.Destinatario, datos.NombrePlantilla, datos.Idioma, datos.Valores);
                    return MostrarResultado(respuesta, salida, simulado);
                }
                catch (TaskCanceledException)
                {
                    salida.WriteLine("Se agotó el tiempo para confirmar la respuesta. Revisá WhatsApp y Meta antes de repetir el envío.");
                    return 1;
                }
                catch (HttpRequestException)
                {
                    MostrarErrorHttp(conexion, salida);
                    return 1;
                }
            }
        }

        private static int MostrarResultado(string respuesta, TextWriter salida, bool simulado)
        {
            try
            {
                var datos = JObject.Parse(respuesta);
                if (datos["messages"] is JArray mensajes && mensajes.Count > 0 &&
                    mensajes[0] is JObject mensaje && mensaje["id"]?.Type == JTokenType.String &&
                    !string.IsNullOrWhiteSpace((string?)mensaje["id"]))
                {
                    salida.WriteLine(simulado ? "SIMULACIÓN CORRECTA: se recibió una aceptación ficticia; no se envió ningún mensaje."
                        : "Meta aceptó la solicitud y devolvió un identificador de mensaje. Revisá tu WhatsApp para confirmar la entrega.");
                    return 0;
                }
            }
            catch (JsonException) { }
            salida.WriteLine("La respuesta no permite confirmar la aceptación. Revisá Meta antes de repetir el envío.");
            return 1;
        }

        private static void MostrarErrorHttp(ConexionPrueba conexion, TextWriter salida)
        {
            salida.WriteLine(conexion.CodigoHttp.HasValue ? "Meta respondió con HTTP " + conexion.CodigoHttp.Value + "."
                : "No se recibió una respuesta HTTP confirmada. Revisá la conexión y el estado en Meta antes de reintentar.");
            if (conexion.CodigoMeta.HasValue) salida.WriteLine("Código de error de Meta: " + conexion.CodigoMeta.Value + ".");
            if (conexion.CodigoMeta == 190) salida.WriteLine("Revisá la vigencia y los permisos del token en Meta.");
            else if (conexion.CodigoMeta == 131031) salida.WriteLine("Meta informa un bloqueo de la cuenta comercial; revisá su estado en soporte.");
            else if (conexion.CodigoMeta == 132000 || conexion.CodigoMeta == 132001)
                salida.WriteLine("Revisá el nombre, idioma y cantidad de variables de la plantilla aprobada.");
            salida.WriteLine("La herramienta no vuelve a enviar automáticamente.");
        }

        private sealed class DatosPrueba
        {
            internal ConfiguracionWhatsApp Configuracion = null!;
            internal string Destinatario = "";
            internal string NombrePlantilla = "";
            internal string Idioma = "";
            internal string[] Valores = Array.Empty<string>();
        }
    }

    internal sealed class ConexionPrueba : IDisposable
    {
        private readonly RegistroHttp registro;
        internal HttpClient Cliente { get; }
        internal int? CodigoHttp => registro.CodigoHttp;
        internal int? CodigoMeta => registro.CodigoMeta;

        internal ConexionPrueba(HttpMessageHandler transporte)
        {
            registro = new RegistroHttp { InnerHandler = transporte };
            Cliente = new HttpClient(registro) { Timeout = TimeSpan.FromSeconds(30) };
        }

        public void Dispose() => Cliente.Dispose();

        private sealed class RegistroHttp : DelegatingHandler
        {
            internal int? CodigoHttp;
            internal int? CodigoMeta;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken cancelacion)
            {
                HttpResponseMessage respuesta = await base.SendAsync(solicitud, cancelacion);
                try
                {
                    CodigoHttp = (int)respuesta.StatusCode;
                    if (!respuesta.IsSuccessStatusCode && respuesta.Content != null)
                    {
                        try
                        {
                            var datos = JObject.Parse(await respuesta.Content.ReadAsStringAsync());
                            if (datos["error"] is JObject error && error["code"]?.Type == JTokenType.Integer &&
                                int.TryParse(error["code"]!.ToString(), out int numero)) CodigoMeta = numero;
                        }
                        catch (JsonException) { }
                    }
                    return respuesta;
                }
                catch
                {
                    respuesta.Dispose();
                    throw;
                }
            }
        }
    }
}
