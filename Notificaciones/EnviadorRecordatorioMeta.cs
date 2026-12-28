using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Notificaciones
{
    public sealed class EnviadorRecordatorioMeta : IEnviadorRecordatorioWhatsApp
    {
        private readonly ConfiguracionRecordatoriosWhatsApp configuracion;
        private readonly EnviadorWhatsApp enviador;
        public int BarberiaId { get { return configuracion.BarberiaId; } }

        public EnviadorRecordatorioMeta(int barberiaId, ConfiguracionRecordatoriosWhatsApp configuracion, HttpClient cliente)
        {
            if (configuracion == null || barberiaId <= 0 || configuracion.BarberiaId != barberiaId)
                throw new ArgumentException("La configuración no corresponde a esta barbería.");
            if (!configuracion.Habilitado) throw new InvalidOperationException("El envío de recordatorios de esta barbería está desactivado.");
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));
            this.configuracion = configuracion;
            enviador = new EnviadorWhatsApp(configuracion.CrearTransporte(), cliente);
        }

        public async Task<string> EnviarAsync(string destinatario, string[] valores)
        {
            if (valores == null || valores.Length != 6) throw new ArgumentException("La plantilla de recordatorios requiere seis valores.");
            string json = await enviador.EnviarPlantillaAsync(BarberiaId, destinatario,
                configuracion.NombrePlantilla, configuracion.Idioma, valores);
            var respuesta = JObject.Parse(json);
            var id = respuesta["messages"]?[0]?["id"];
            if (id?.Type != JTokenType.String || string.IsNullOrWhiteSpace((string?)id))
                throw new InvalidOperationException("No se pudo confirmar el identificador de aceptación.");
            return (string)id!;
        }
    }
}
