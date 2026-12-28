using System;

namespace Dominio
{
    public sealed class CorreoRecuperacionPendiente
    {
        public long Id { get; set; }
        public Guid LeaseId { get; set; }
        public Guid RecuperacionId { get; set; }
        public int Tipo { get; set; }
        public int Intentos { get; set; }
        public string Email { get; set; } = string.Empty;
        public string NombreLocal { get; set; } = string.Empty;
        public byte[] Nonce { get; set; } = Array.Empty<byte>();
        public byte[] TokenHash { get; set; } = Array.Empty<byte>();
        public DateTime VenceUtc { get; set; }
    }
}
