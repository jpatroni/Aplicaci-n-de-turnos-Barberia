using System.ComponentModel.DataAnnotations;

namespace Barberia.Api.Dtos
{
    public class IniciarSesionSolicitud
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        [StringLength(254)]

        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        public string Contrasena { get; set; } = string.Empty;
    }

}


