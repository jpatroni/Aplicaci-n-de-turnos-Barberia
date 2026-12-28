using Barberia.Api.Servicios;
using Microsoft.AspNetCore.Mvc;
using Barberia.Api.Dtos;
using Barberia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using BarberUP.Seguridad;
using System.Data.Common;
using System.Globalization;

namespace Barberia.Api.Controllers
{
    [ApiController]
    [Route("api/autenticacion")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError,
        "application/problem+json")]
    public class AutenticacionController : ControllerBase
    {
        private readonly IServicioAutenticacion _servicio;
        private readonly IGeneradorTokens _generadorTokens;
        private readonly IControlIntentosIngreso _controlIngreso;

        public AutenticacionController(
            IServicioAutenticacion servicio,
            IGeneradorTokens generadorTokens,
            IControlIntentosIngreso controlIngreso)
        {
            _servicio = servicio;
            _generadorTokens = generadorTokens;
            _controlIngreso = controlIngreso;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [EndpointSummary("Iniciar sesión y obtener un token")]
        [EndpointDescription("Usá el correo y la contraseña de una cuenta existente. Copiá el token de la respuesta y pegalo en Authorize. El rol y barberiaId se obtienen de SQL y no se eligen en la solicitud. Las cuentas locales deben pertenecer a una barbería activa; TotalManager es global.")]
        [ProducesResponseType(typeof(IniciarSesionRespuesta), StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType(typeof(string), StatusCodes.Status401Unauthorized, "text/plain")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
        public IActionResult IniciarSesion(
            [FromBody] IniciarSesionSolicitud solicitud)
        {
            ResultadoControlIngreso limite;
            try
            {
                limite = _controlIngreso.Reservar(solicitud.Email,
                    HttpContext.Connection.RemoteIpAddress?.ToString() ?? "");
            }
            catch (DbException)
            {
                return Problem(statusCode: 503, title: "No pudimos verificar el ingreso. Intentá nuevamente más tarde.");
            }
            if (!limite.Permitido)
            {
                Response.Headers.RetryAfter = limite.EsperaSegundos.ToString(CultureInfo.InvariantCulture);
                return Problem(statusCode: 429, title: "Se alcanzó el límite de intentos. Esperá unos minutos y volvé a intentar.");
            }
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
                BarberiaId = usuario.BarberiaId,
                Token = _generadorTokens.Generar(usuario)
            });
        }
    }
}
