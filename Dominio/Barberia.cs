using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dominio
{
    public class Barberia
    {
  public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;
        public string Telefono { get; set; } = string.Empty;
        public string WhatsApp { get; set; } = string.Empty;
        public string Instagram { get; set; } = string.Empty;
        public HorarioAtencionBarberia Horario { get; set; } = HorarioAtencionBarberia.Predeterminado;



    }
}
