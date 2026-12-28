using System;

namespace Dominio
{
    // Primera versión para locales de Argentina. La zona del servidor no decide la hora del negocio.
    public static class HorarioTurnos
    {
        public const string IdZona = "Argentina Standard Time";
        private static readonly TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById(IdZona);
        public static DateTime Ahora { get { return DesdeUtc(DateTime.UtcNow); } }
        public static DateTime DesdeUtc(DateTime utc)
        {
            if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe estar en UTC.");
            return TimeZoneInfo.ConvertTimeFromUtc(utc, zona);
        }
        public static DateTime A_Utc(DateTime fechaDelLocal)
        {
            var fecha = DateTime.SpecifyKind(fechaDelLocal, DateTimeKind.Unspecified);
            if (zona.IsInvalidTime(fecha) || zona.IsAmbiguousTime(fecha))
                throw new ArgumentException("La hora del turno no es válida en la zona del negocio.");
            return TimeZoneInfo.ConvertTimeToUtc(fecha, zona);
        }
    }
}
