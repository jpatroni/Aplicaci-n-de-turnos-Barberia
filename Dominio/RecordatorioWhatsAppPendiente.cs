using System;

namespace Dominio
{
    public enum EstadoRecordatorioWhatsApp : byte
    {
        Pendiente = 0,
        Aceptado = 1,
        Cancelado = 2,
        DatosInvalidos = 3,
        Incierto = 4,
        Enviando = 5
    }

    public sealed class RecordatorioWhatsAppPendiente
    {
        public long Id { get; set; }
        public Guid LeaseId { get; set; }
        public int BarberiaId { get; set; }
        public string Telefono { get; set; } = string.Empty;
        public RecordatorioTurnoPendiente Turno { get; set; } = new RecordatorioTurnoPendiente();
    }
}
