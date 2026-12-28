using System;

namespace Dominio
{
    public sealed class PreferenciaWhatsApp
    {
        public string Telefono { get; set; } = string.Empty;
        public bool PermiteRecordatorios { get; set; }
        public DateTime? ConsentimientoUtc { get; set; }
        public DateTime? RetiradoUtc { get; set; }
    }
}
