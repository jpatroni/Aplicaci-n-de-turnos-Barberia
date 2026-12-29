using System;

namespace Dominio
{
    public sealed class InicioProgramadorAvisos
    {
        public bool Permitido { get; }
        public bool Repetido { get; }
        public Guid ReservaId { get; }
        public string UltimaTarea { get; }

        public InicioProgramadorAvisos(bool permitido, bool repetido, Guid reservaId, string ultimaTarea)
        {
            Permitido = permitido;
            Repetido = repetido;
            ReservaId = reservaId;
            UltimaTarea = ultimaTarea ?? string.Empty;
        }
    }
}
