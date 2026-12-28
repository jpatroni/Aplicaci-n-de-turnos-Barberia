using System;

namespace Dominio
{
    public sealed class RecordatorioTurnoPendiente
    {
        public long Id { get; set; }
        public Guid LeaseId { get; set; }
        public int Intentos { get; set; }
        public int BarberiaId { get; set; }
        public string Slug { get; set; } = "";
        public string NombreLocal { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string Email { get; set; } = "";
        public string Barbero { get; set; } = "";
        public string Servicio { get; set; } = "";
        public DateTime FechaHoraLocal { get; set; }
    }
}
