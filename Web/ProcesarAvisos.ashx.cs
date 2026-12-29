using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using Notificaciones;

namespace Aplicación_de_turnos_Barberia
{
    // Sin sesion de navegador. Solo una llamada HTTPS firmada puede iniciar el trabajo.
    public sealed class ProcesarAvisos : HttpTaskAsyncHandler
    {
        public override bool IsReusable => false;

        public override async Task ProcessRequestAsync(HttpContext context)
        {
            PrepararRespuesta(context);
            if (!context.Request.IsSecureConnection) { Responder(context, 403, "HTTPS_REQUIRED"); return; }
            if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.Ordinal))
            { context.Response.AddHeader("Allow", "POST"); Responder(context, 405, "METHOD_NOT_ALLOWED"); return; }
            if (context.Request.QueryString.Count != 0) { Responder(context, 400, "INVALID_REQUEST"); return; }
            if (!ConfiguracionProgramadorAvisos.Habilitado()) { Responder(context, 404, "NOT_AVAILABLE"); return; }
            if (context.Request.ContentLength > 1024) { Responder(context, 413, "REQUEST_TOO_LARGE"); return; }
            try
            {
                var configuracion = ConfiguracionProgramadorAvisos.Cargar();
                byte[] cuerpo = LeerCuerpo(context.Request.InputStream);
                if (cuerpo.Length > 1024) { Responder(context, 413, "REQUEST_TOO_LARGE"); return; }
                var permiso = new VerificadorQStash(configuracion).Verificar(context.Request.Headers["Upstash-Signature"], cuerpo);
                if (permiso == null) { Responder(context, 401, "UNAUTHORIZED"); return; }
                // El cuerpo firmado es solo la señal del reloj; nunca aporta destinatarios, fechas o IDs.
                string texto = Encoding.UTF8.GetString(cuerpo).Trim();
                if (texto != "" && texto != "{}") { Responder(context, 400, "INVALID_REQUEST"); return; }
                context.Server.ScriptTimeout = 180;
                var tareas = configuracion.ProcesarEnvios ? TareasAvisosServidor.Crear() : new TareaAvisoProgramado[0];
                var resultado = await new EjecutorAvisosProgramados().EjecutarAsync(permiso, tareas,
                    () => context.Response.IsClientConnected).ConfigureAwait(false);
                Responder(context, resultado.Errores == 0 ? 200 : 503, resultado.Errores == 0 ? "OK" : "PROCESSING_FAILED");
            }
            catch (ConfigurationErrorsException) { Responder(context, 503, "NOT_CONFIGURED"); }
            catch (SqlException) { Responder(context, 503, "PROCESSING_FAILED"); }
            catch (Exception ex) when (!(ex is System.Threading.ThreadAbortException) && !(ex is OutOfMemoryException) && !(ex is AccessViolationException))
            { Responder(context, 503, "PROCESSING_FAILED"); }
        }

        private static byte[] LeerCuerpo(Stream entrada)
        {
            using (var salida = new MemoryStream())
            {
                byte[] bloque = new byte[256];
                int leidos;
                while (salida.Length <= 1024 && (leidos = entrada.Read(bloque, 0, Math.Min(bloque.Length, 1025 - (int)salida.Length))) > 0)
                    salida.Write(bloque, 0, leidos);
                return salida.ToArray();
            }
        }

        private static void PrepararRespuesta(HttpContext contexto)
        {
            contexto.Response.TrySkipIisCustomErrors = true;
            contexto.Response.ContentType = "text/plain; charset=utf-8";
            contexto.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            contexto.Response.Cache.SetNoStore();
            contexto.Response.AddHeader("X-Content-Type-Options", "nosniff");
            contexto.Response.AddHeader("Referrer-Policy", "no-referrer");
        }

        private static void Responder(HttpContext contexto, int estado, string texto)
        { contexto.Response.StatusCode = estado; contexto.Response.Write(texto); }
    }
}
