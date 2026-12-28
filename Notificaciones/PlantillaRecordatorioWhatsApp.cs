using System;
using System.Globalization;
using Dominio;

namespace Notificaciones
{
    public static class PlantillaRecordatorioWhatsApp
    {
        public const string Nombre = "barberup_recordatorio_turno_v1";
        public const string Idioma = "es_AR";

        private static readonly CultureInfo cultura = CultureInfo.GetCultureInfo("es-AR");

        // barberiaId debe provenir del contexto autorizado del servidor.
        public static string[] CrearValores(int barberiaId, RecordatorioTurnoPendiente recordatorio)
        {
            ValidarBarberia(barberiaId, recordatorio);
            ValidarFecha(recordatorio.FechaHoraLocal);

            // El orden corresponde a {{1}}, {{2}}, ... {{6}} del cuerpo en Meta.
            return new[]
            {
                TextoObligatorio(recordatorio.Cliente, nameof(recordatorio.Cliente)),
                TextoObligatorio(recordatorio.NombreLocal, nameof(recordatorio.NombreLocal)),
                recordatorio.FechaHoraLocal.ToString("d 'de' MMMM 'de' yyyy", cultura),
                recordatorio.FechaHoraLocal.ToString("HH:mm", cultura),
                TextoObligatorio(recordatorio.Servicio, nameof(recordatorio.Servicio)),
                TextoObligatorio(recordatorio.Barbero, nameof(recordatorio.Barbero))
            };
        }

        private static void ValidarBarberia(int barberiaId, RecordatorioTurnoPendiente recordatorio)
        {
            if (recordatorio == null)
                throw new ArgumentNullException(nameof(recordatorio));

            if (barberiaId <= 0 || recordatorio.BarberiaId != barberiaId)
                throw new InvalidOperationException(
                    "El recordatorio no corresponde a esta barbería.");
        }

        private static void ValidarFecha(DateTime fecha)
        {
            if (fecha == default || fecha.Kind == DateTimeKind.Utc)
                throw new ArgumentException(
                    "El recordatorio debe contener la fecha y hora local del turno.", nameof(fecha));
        }

        private static string TextoObligatorio(string valor, string campo)
        {
            if (string.IsNullOrWhiteSpace(valor))
                throw new ArgumentException("Falta un dato necesario del recordatorio.", campo);

            return valor.Trim();
        }
    }
}
