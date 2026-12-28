using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Herramientas.WhatsApp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Notificaciones;

namespace Pruebas.WhatsAppSimulado
{
    internal static partial class Program
    {
        private static ConfiguracionRecordatoriosWhatsApp EmisorFicticio(int local, bool habilitado = false)
        {
            return ConfiguracionRecordatoriosWhatsApp.Crear(local, "100000000000000" + local,
                "token-ficticio-local-" + local + new string('x', 600), "v25.0", "barberup_recordatorio_turno_v1", "es_AR", habilitado);
        }

        private static async Task ProbarEmisoresPrivados()
        {
            var config = EmisorFicticio(1);
            Comprobar(!config.Habilitado && !JsonConvert.SerializeObject(config).Contains(config.TokenAcceso),
                "La configuración empieza desactivada y su serialización habitual omite el token");
            var variables = new Dictionary<string, string>
            {
                ["BARBERUP_WHATSAPP_2_PHONE_NUMBER_ID"] = "1000000000000002", ["BARBERUP_WHATSAPP_2_TOKEN"] = "token-ficticio-dos",
                ["BARBERUP_WHATSAPP_2_API_VERSION"] = "v25.0", ["BARBERUP_WHATSAPP_2_TEMPLATE"] = "plantilla_dos",
                ["BARBERUP_WHATSAPP_2_LANGUAGE"] = "es_AR", ["BARBERUP_WHATSAPP_TOKEN"] = "token-global-no-usar"
            };
            string? Leer(string nombre) => variables.TryGetValue(nombre, out var valor) ? valor : null;
            var segundo = ConfiguracionRecordatoriosWhatsApp.Cargar(2, Leer);
            Comprobar(segundo.BarberiaId == 2 && segundo.TokenAcceso == "token-ficticio-dos" && !segundo.Habilitado,
                "Se carga solo la configuración del prefijo de la barbería pedida");
            await EsperarError<ConfigurationErrorsException>(() => { ConfiguracionRecordatoriosWhatsApp.Cargar(1, Leer); return Task.CompletedTask; });
            Comprobar(true, "Una configuración faltante no reutiliza otro local ni el token global");
            await EsperarError<ConfigurationErrorsException>(() => { ConfiguracionRecordatoriosWhatsApp.Crear(1, "../emisor", "ficticio", "v25.0", "plantilla", "es_AR"); return Task.CompletedTask; });
            await EsperarError<ConfigurationErrorsException>(() => { ConfiguracionRecordatoriosWhatsApp.Crear(1, "12345", "ficticio\r\nCabecera", "v25.0", "plantilla", "es_AR"); return Task.CompletedTask; });
            Comprobar(true, "Se rechazan rutas en el ID y controles en el token antes de construir una petición");

            var consulta = new TransporteConsultaFicticio(config.IdNumeroTelefono);
            using var clienteConsulta = new HttpClient(consulta);
            var comprobador = new ComprobadorEmisorWhatsApp(clienteConsulta);
            var resultado = await comprobador.ComprobarAsync(1, config);
            Comprobar(resultado.AccesoConfirmado && resultado.NumeroVisible == "15550000001", "La consulta de lectura confirma el ID y el número emisor del ejemplo ficticio");
            Comprobar(consulta.Metodo == "GET" && consulta.Url == "https://graph.facebook.com/v25.0/1000000000000001?fields=id,display_phone_number"
                && consulta.Token == config.TokenAcceso && !consulta.Url.Contains(config.TokenAcceso),
                "La comprobación usa GET y Bearer por petición, sin token en la URL ni /messages");
            await EsperarError<ArgumentException>(() => comprobador.ComprobarAsync(2, config));
            Comprobar(consulta.Llamadas == 1, "Comprobar otro local se rechaza antes de invocar el transporte");
            consulta.Id = "otro-id-ficticio";
            Comprobar(!(await comprobador.ComprobarAsync(1, config)).AccesoConfirmado, "Una respuesta con otro ID no confirma el emisor");
            consulta.Estado = HttpStatusCode.Unauthorized;
            consulta.DetallePrivado = config.TokenAcceso;
            var rechazado = await comprobador.ComprobarAsync(1, config);
            Comprobar(!rechazado.AccesoConfirmado && rechazado.CodigoHttp == 401 && rechazado.CodigoMeta == 190
                && !JsonConvert.SerializeObject(rechazado).Contains(config.TokenAcceso),
                "El rechazo conserva solo códigos de diagnóstico, sin el mensaje privado del proveedor");

            var transporte = new TransporteSimulado();
            using var clienteEnvio = new HttpClient(transporte);
            await EsperarError<InvalidOperationException>(() => { new EnviadorRecordatorioMeta(1, config, clienteEnvio); return Task.CompletedTask; });
            await EsperarError<ArgumentException>(() => { new EnviadorRecordatorioMeta(2, EmisorFicticio(1, true), clienteEnvio); return Task.CompletedTask; });
            Comprobar(transporte.Solicitudes.Count == 0, "Un emisor desactivado o de otra barbería no puede iniciar recordatorios");
            var adaptador = new EnviadorRecordatorioMeta(2, EmisorFicticio(2, true), clienteEnvio);
            string id = await adaptador.EnviarAsync("15550000002", new[] { "Ana", "Local ficticio 2", "22 de diciembre", "18:00", "Corte", "Martín" });
            var solicitud = transporte.Solicitudes.Single();
            Comprobar(id == "wamid.simulado-1" && adaptador.BarberiaId == 2 && solicitud.Token == EmisorFicticio(2).TokenAcceso
                && (string?)JObject.Parse(solicitud.Json)["to"] == "15550000002", "El adaptador devuelve la aceptación usando las credenciales del local correcto");
            await EsperarError<ArgumentException>(() => adaptador.EnviarAsync("15550000002", new[] { "incompleto" }));
            Comprobar(transporte.Solicitudes.Count == 1, "El adaptador no transmite un recordatorio sin sus seis variables");

            string carpeta = Path.Combine(Path.GetTempPath(), "BarberUP_WA_Config_Test_" + Guid.NewGuid().ToString("N"));
            await EsperarError<ArgumentException>(() => { new AlmacenEmisorPrivado("ruta-relativa"); return Task.CompletedTask; });
            Comprobar(true, "El almacén rechaza rutas relativas para la configuración privada");
            await EsperarError<ConfigurationErrorsException>(() => { new AlmacenEmisorPrivado(Path.Combine(Directory.GetCurrentDirectory(), "Herramientas", "WhatsApp", "privado")); return Task.CompletedTask; });
            Comprobar(true, "El almacén impide guardar una configuración dentro del repositorio");
            var almacen = new AlmacenEmisorPrivado(carpeta);
            try
            {
                almacen.Guardar(config);
                var cargada = almacen.Leer(1);
                Comprobar(cargada.BarberiaId == 1 && cargada.TokenAcceso == config.TokenAcceso && !cargada.Habilitado,
                    "El almacén privado conserva el token largo y el local, con envíos desactivados");
                Comprobar(!Encoding.UTF8.GetString(File.ReadAllBytes(almacen.Ruta(1))).Contains(config.TokenAcceso),
                    "El archivo local no contiene el token como texto plano");
                File.Copy(almacen.Ruta(1), almacen.Ruta(2));
                await EsperarError<ConfigurationErrorsException>(() => { almacen.Leer(2); return Task.CompletedTask; });
                Comprobar(true, "Un archivo de otro local no se acepta al cambiarle el nombre");
                almacen.Guardar(config);
                Comprobar(Directory.GetFiles(carpeta, "*.tmp").Length == 0 && almacen.Leer(1).TokenAcceso == config.TokenAcceso,
                    "Reemplazar la configuración no deja archivos temporales");
                await EsperarError<InvalidOperationException>(() => { almacen.Guardar(EmisorFicticio(1, true)); return Task.CompletedTask; });
                Comprobar(!almacen.Leer(1).Habilitado, "La herramienta no permite guardar una activación de envíos");

                string guion = string.Join(Environment.NewLine, new[] { "1", config.IdNumeroTelefono, "v25.0", "", "", "GUARDAR", "" });
                var salida = new StringWriter();
                var verificacion = new TransporteConsultaFicticio(config.IdNumeroTelefono);
                int guardado = await ConfigurarEmisor.EjecutarAsync(false, new StringReader(guion), salida,
                    () => config.TokenAcceso, () => new HttpClient(verificacion), local => local == 1 ? "Local ficticio" : null, almacen);
                Comprobar(guardado == 0 && verificacion.Llamadas == 1 && verificacion.Metodo == "GET" && !salida.ToString().Contains(config.TokenAcceso),
                    "La consola configura solo después de GUARDAR, consulta sin enviar y no imprime el token");
                var textoRechazado = new StringWriter();
                var emisorRechazado = new TransporteConsultaFicticio(config.IdNumeroTelefono) { Estado = HttpStatusCode.Unauthorized, DetallePrivado = config.TokenAcceso };
                int error = await ConfigurarEmisor.EjecutarAsync(false, new StringReader(guion), textoRechazado,
                    () => config.TokenAcceso, () => new HttpClient(emisorRechazado), _ => "Local ficticio", almacen);
                Comprobar(error == 1 && textoRechazado.ToString().Contains("190") && !textoRechazado.ToString().Contains(config.TokenAcceso),
                    "Un error de Meta se muestra sin detalles privados ni activación");
                string antes = Convert.ToBase64String(File.ReadAllBytes(almacen.Ruta(1)));
                int cancelado = await ConfigurarEmisor.EjecutarAsync(false, new StringReader(guion.Replace("GUARDAR", "")), new StringWriter(),
                    () => "otro-token-ficticio", () => new HttpClient(new TransporteConsultaFicticio(config.IdNumeroTelefono)), _ => "Local ficticio", almacen);
                Comprobar(cancelado == 2 && antes == Convert.ToBase64String(File.ReadAllBytes(almacen.Ruta(1))),
                    "Cancelar el guardado conserva el archivo privado anterior");
            }
            finally
            {
                string destino = Path.GetFullPath(carpeta);
                string raiz = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!destino.StartsWith(raiz, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(destino).StartsWith("BarberUP_WA_Config_Test_", StringComparison.Ordinal))
                    throw new InvalidOperationException("No se elimina una carpeta fuera del ensayo.");
                if (Directory.Exists(destino)) Directory.Delete(destino, true);
            }
        }
    }

    internal sealed class TransporteConsultaFicticio : HttpMessageHandler
    {
        internal string Id, Url = "", Metodo = "", Token = "", DetallePrivado = "";
        internal int Llamadas;
        internal HttpStatusCode Estado = HttpStatusCode.OK;
        internal TransporteConsultaFicticio(string id) { Id = id; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken cancelacion)
        {
            cancelacion.ThrowIfCancellationRequested(); Llamadas++;
            Url = solicitud.RequestUri!.AbsoluteUri; Metodo = solicitud.Method.Method; Token = solicitud.Headers.Authorization!.Parameter!;
            string json = Estado == HttpStatusCode.OK
                ? JsonConvert.SerializeObject(new { id = Id, display_phone_number = "+1 555 000 0001" })
                : JsonConvert.SerializeObject(new { error = new { code = 190, message = DetallePrivado } });
            return Task.FromResult(new HttpResponseMessage(Estado) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }
}
