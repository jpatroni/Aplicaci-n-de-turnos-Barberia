using Barberia.Api.Servicios;
using Microsoft.AspNetCore.Mvc;
using Barberia.Api.Dtos;
using Barberia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;

namespace Barberia.Api.Controllers
{
    [ApiController]
    [Route("api/autenticacion")]
    public class AutenticacionController : ControllerBase
    {
        private readonly IServicioAutenticacion _servicio;
        private readonly IGeneradorTokens _generadorTokens;

        public AutenticacionController(
            IServicioAutenticacion servicio,
            IGeneradorTokens generadorTokens)
        {
            _servicio = servicio;
            _generadorTokens = generadorTokens;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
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

            return Ok(new IniciarSesionRespuesta
            {
                Id = usuario.Id,
                Email = usuario.Email,
                Perfil = usuario.Perfil,
                Token = _generadorTokens.Generar(usuario)
            });
        }
    }
}
