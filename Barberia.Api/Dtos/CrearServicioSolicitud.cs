using System.ComponentModel.DataAnnotations;
using Barberia.Api.Validaciones;

namespace Barberia.Api.Dtos
{
    public class CrearServicioSolicitud
    {
        [Required(ErrorMessage = "El nombre del servicio es obligatorio.")]
        [StringLength(100,
    ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

      

        [Range(1, int.MaxValue,
     ErrorMessage = "La duración estimada debe ser mayor que cero.")]
        public int DuracionMinutos { get; set; }


        [MayorQueCero(ErrorMessage = "El precio debe ser mayor que cero.")]
        [Range(typeof(decimal), "0", "99999999.99",
    ParseLimitsInInvariantCulture = true,
    ErrorMessage = "El precio supera el máximo admitido.")]
        public decimal Precio { get; set; }


    }
}