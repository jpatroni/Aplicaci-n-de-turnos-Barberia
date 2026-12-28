using System;
using System.Threading.Tasks;
using Datos;
using Dominio;

namespace Notificaciones
{
    public sealed class ProcesadorRecordatoriosWhatsApp
    {
        private readonly int barberiaId;
        private readonly IEnviadorRecordatorioWhatsApp enviador;
        private readonly RecordatorioWhatsAppDatos datos;
        private readonly Func<DateTime> reloj;

        // No hay transporte real por defecto: esta etapa se ejecuta con emisores simulados.
        public ProcesadorRecordatoriosWhatsApp(int barberiaId, IEnviadorRecordatorioWhatsApp enviador,
            RecordatorioWhatsAppDatos? datos = null, Func<DateTime>? reloj = null)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            this.enviador = enviador ?? throw new ArgumentNullException(nameof(enviador));
            if (enviador.BarberiaId != barberiaId)
                throw new ArgumentException("El emisor no corresponde a esta barbería.", nameof(enviador));
            this.barberiaId = barberiaId;
            this.datos = datos ?? new RecordatorioWhatsAppDatos();
            this.reloj = reloj ?? (() => DateTime.UtcNow);
        }

        public Task<int> ProcesarAsync(int maximo = 5) => ProcesarAsync(maximo, null);

        public async Task<int> ProcesarAsync(int maximo, Func<bool>? continuar)
        {
            if (maximo < 1 || maximo > 20) throw new ArgumentOutOfRangeException(nameof(maximo));
            if (continuar != null && !continuar()) return 0;
            datos.Preparar(barberiaId, reloj());
            int aceptados = 0;
            for (int i = 0; i < maximo; i++)
            {
                if (continuar != null && !continuar()) break;
                if (enviador.BarberiaId != barberiaId) throw new InvalidOperationException("Cambió la barbería del emisor.");
                var tomado = datos.Tomar(barberiaId, reloj());
                if (tomado == null) break;
                var vigente = datos.ComenzarEnvio(tomado, barberiaId, reloj());
                if (vigente == null) { datos.CancelarPendiente(tomado, barberiaId, reloj()); continue; }
                if (await IntentarEnvio(vigente)) aceptados++;
            }
            return aceptados;
        }

        private async Task<bool> IntentarEnvio(RecordatorioWhatsAppPendiente vigente)
        {
            string[] valores;
            try { valores = PlantillaRecordatorioWhatsApp.CrearValores(barberiaId, vigente.Turno); }
            catch (ArgumentException ex)
            {
                datos.Completar(vigente, barberiaId, reloj(), EstadoRecordatorioWhatsApp.DatosInvalidos, error: ex.GetType().Name);
                return false;
            }
            string idMensaje;
            try { idMensaje = await enviador.EnviarAsync(vigente.Telefono, valores); }
            catch (Exception ex)
            {
                // El proveedor podría haber recibido el envío: no reintentarlo automáticamente.
                datos.Completar(vigente, barberiaId, reloj(), EstadoRecordatorioWhatsApp.Incierto, error: ex.GetType().Name);
                return false;
            }
            bool aceptado = !string.IsNullOrWhiteSpace(idMensaje) && idMensaje.Length <= 512;
            datos.Completar(vigente, barberiaId, reloj(), aceptado ? EstadoRecordatorioWhatsApp.Aceptado : EstadoRecordatorioWhatsApp.Incierto,
                idMensaje: aceptado ? idMensaje : null, error: aceptado ? null : "RespuestaSinIdentificador");
            return aceptado;
        }
    }
}
