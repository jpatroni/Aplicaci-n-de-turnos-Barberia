using Barberia.Api.Servicios;
using Microsoft.AspNetCore.Mvc;
using Barberia.Api.Dtos;

namespace Barberia.Api.Controllers
{
    [ApiController]
    [Route("api/autenticacion")]
    public class AutenticacionController : ControllerBase
    {
        private readonly ServicioAutenticacion _servicio;

        public AutenticacionController(ServicioAutenticacion servicio)
        {
            _servicio = servicio;
        }

        [HttpPost("login")]
        public IActionResult IniciarSesion(
    [FromBody] IniciarSesionSolicitud solicitud)
        {
            var usuario = _servicio.Autenticar(
                solicitud.Email,
                solicitud.Contrasena);

            if (usuario == null)
            {
                return Unauthorized("El correo o la contraseña no son correctos.");
            }

            return Ok(new
            {
                usuario.Id,
                usuario.Email,
                usuario.Perfil
            });
        }
    }
}