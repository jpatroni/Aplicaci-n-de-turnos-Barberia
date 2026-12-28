using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Notificaciones;

namespace Herramientas.WhatsApp
{
    internal static class ConfigurarEmisor
    {
        internal static async Task<int> EjecutarAsync(bool revisar, TextReader entrada, TextWriter salida,
            Func<string> leerToken, Func<HttpClient> crearCliente, Func<int, string?> nombreLocal, AlmacenEmisorPrivado almacen)
        {
            try
            {
                salida.WriteLine(revisar ? "Revisión privada del emisor de WhatsApp." : "Configuración privada de WhatsApp por barbería.");
                salida.WriteLine("Se consulta el emisor en Meta con GET. No se envían mensajes ni se procesan turnos.");
                int local = int.Parse(Pedir(entrada, salida, "ID local de la barbería", "1"), CultureInfo.InvariantCulture);
                string? nombre = nombreLocal(local);
                if (local <= 0 || string.IsNullOrWhiteSpace(nombre)) throw new InvalidOperationException();
                salida.WriteLine("Barbería: " + UnaLinea(nombre!));
                ConfiguracionRecordatoriosWhatsApp config;
                if (revisar) config = almacen.Leer(local);
                else
                {
                    string id = Pedir(entrada, salida, "Phone Number ID del emisor en Meta", "");
                    string version = Pedir(entrada, salida, "Versión de API que muestra Meta", "");
                    string plantilla = Pedir(entrada, salida, "Nombre exacto de la plantilla de recordatorio", PlantillaRecordatorioWhatsApp.Nombre);
                    string idioma = Pedir(entrada, salida, "Código de idioma", PlantillaRecordatorioWhatsApp.Idioma);
                    salida.Write("Token de acceso (no se muestra; Escape cancela): ");
                    string token = leerToken(); salida.WriteLine();
                    config = ConfiguracionRecordatoriosWhatsApp.Crear(local, id, token, version, plantilla, idioma);
                }
                using (var cliente = crearCliente())
                {
                    var resultado = await new ComprobadorEmisorWhatsApp(cliente).ComprobarAsync(local, config);
                    if (!resultado.AccesoConfirmado)
                    {
                        salida.WriteLine("No se confirmó el acceso al emisor. HTTP " + resultado.CodigoHttp + ".");
                        if (resultado.CodigoMeta.HasValue) salida.WriteLine("Código de Meta: " + resultado.CodigoMeta.Value + ".");
                        salida.WriteLine("Revisá ID, vigencia del token y permisos. No se guardó una configuración nueva.");
                        return 1;
                    }
                    salida.WriteLine("Meta confirmó acceso al ID " + config.IdNumeroTelefono + ". Número emisor: " + resultado.NumeroVisible + ".");
                }
                salida.WriteLine("Plantilla preparada: " + config.NombrePlantilla + " / " + config.Idioma + ".");
                salida.WriteLine("Esta comprobación no verifica la aprobación de la plantilla ni la entrega de mensajes.");
                salida.WriteLine("Los recordatorios automáticos siguen DESACTIVADOS.");
                if (revisar) return 0;
                salida.Write("Para asociar este emisor a esta barbería y guardarlo protegido, escribí GUARDAR; Enter cancela: ");
                if (!string.Equals(entrada.ReadLine()?.Trim(), "GUARDAR", StringComparison.OrdinalIgnoreCase))
                { salida.WriteLine("Cancelado sin guardar la configuración."); return 2; }
                almacen.Guardar(config);
                salida.WriteLine("Configuración guardada fuera del repositorio, protegida para este usuario de Windows.");
                salida.WriteLine("No se modificó el hosting. No se enviaron mensajes. No se activó ningún procesador.");
                return 0;
            }
            catch (OperationCanceledException) { salida.WriteLine("Operación cancelada o sin respuesta confirmada. No se activaron envíos."); return 2; }
            catch (Exception ex)
            {
                salida.WriteLine("No se completó la operación (" + ex.GetType().Name + "). No se mostrarán detalles privados.");
                return 1;
            }
        }

        private static string Pedir(TextReader entrada, TextWriter salida, string titulo, string defecto)
        {
            salida.Write(titulo + (defecto.Length == 0 ? "" : " [" + defecto + "]") + ": ");
            string? valor = entrada.ReadLine();
            if (valor == null) throw new OperationCanceledException();
            return string.IsNullOrWhiteSpace(valor) ? defecto : valor.Trim();
        }
        private static string UnaLinea(string valor) => new string(valor.Where(c => !char.IsControl(c)).Take(120).ToArray());
    }
}
