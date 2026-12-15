using System.Collections.Generic;

namespace Dominio
{
    // Información de soporte exclusiva del panel global, separada del catálogo público.
    public sealed class ResumenBarberiaTotalManager
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public int Clientes { get; set; }
        public int Barberos { get; set; }
        public int Servicios { get; set; }
        public int Turnos { get; set; }
        public List<CuentaEquipoTotalManager> Cuentas { get; } = new List<CuentaEquipoTotalManager>();
    }

    public sealed class CuentaEquipoTotalManager
    {
        public int Id { get; set; }
        public int BarberiaId { get; set; }
        public string Email { get; set; } = string.Empty;
        public PerfilUsuario Perfil { get; set; }
    }
}
