using System;

namespace Dominio
{
    // Reglas compartidas por disponibilidad, reserva y reprogramación.
    public static class ReglasTurno
    {
        public static bool EsProximo(Turno turno, DateTime ahora)
        {
            return turno.Estado == EstadoTurno.Confirmado && turno.FechaHora > ahora;
        }

        public static bool EsAsistencia(EstadoTurno estado)
        {
            return estado == EstadoTurno.Atendido || estado == EstadoTurno.NoAsistio;
        }

        // Desde la hora del turno. Un registro equivocado se puede corregir; una cancelación no se modifica.
        public static bool PuedeRegistrarAsistencia(Turno turno, DateTime ahora)
        {
            return turno.FechaHora <= ahora
                && (turno.Estado == EstadoTurno.Confirmado || EsAsistencia(turno.Estado));
        }

        public static bool EsDiaDeAtencion(DateTime fecha)
        {
            return HorarioAtencionBarberia.Predeterminado.Atiende(fecha);
        }

        public static string ValidarFecha(DateTime fecha)
        {
            return ValidarFecha(fecha, HorarioAtencionBarberia.Predeterminado);
        }

        public static string ValidarFecha(DateTime fecha, HorarioAtencionBarberia horario)
        {
            if (fecha.Date < HorarioTurnos.Ahora.Date)
                return "Elegí una fecha de hoy en adelante.";

            if (!horario.Atiende(fecha))
                return "Días y horarios de atención: " + horario.Descripcion + ".";

            return string.Empty;
        }

        public static bool EsHorarioValido(DateTime inicio, DateTime fin, int duracion)
        {
            return EsHorarioValido(inicio, fin, duracion, HorarioAtencionBarberia.Predeterminado);
        }

        public static bool EsHorarioValido(DateTime inicio, DateTime fin, int duracion, HorarioAtencionBarberia horario)
        {
            return duracion > 0
                && horario.Atiende(inicio)
                && inicio.TimeOfDay >= horario.Apertura
                && fin.Date == inicio.Date
                && fin.TimeOfDay <= horario.Cierre
                && inicio.Minute % 30 == 0
                && inicio.Second == 0
                && inicio.Millisecond == 0;
        }
    }
}
