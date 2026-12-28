using Microsoft.AspNetCore.Mvc;
using Barberia.Api.Servicios;
using Barberia.Api.Dtos;
using Barberia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;


namespace Barberia.Api.Controllers
{
    [ApiController]
    [Route("api/servicios")]
    [Authorize(Policy = BarberiaAutorizadaHandler.Politica)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(void), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError,
        "application/problem+json")]

    public class ServiciosController : ControllerBase

    {

        private readonly ICatalogoServicios _catalogo;

        public ServiciosController(ICatalogoServicios catalogo)
        {
            _catalogo = catalogo;
        }

        [HttpGet]
        [EndpointSummary("Listar servicios activos")]
        [EndpointDescription(
            "Requiere una cuenta activa. Devuelve solo servicios de su barbería y permite filtrar por nombre.")]
        [ProducesResponseType(
            typeof(List<ServicioRespuesta>),
            StatusCodes.Status200OK, "application/json")]
        public IActionResult Obtener([FromQuery] string? nombre = null)
        {
            var servicios = _catalogo.BuscarPorNombre(nombre);

            return Ok(servicios);
        }

        [HttpGet("{id:int}")]
        [EndpointSummary("Buscar un servicio activo por ID")]
        [EndpointDescription("Consulta un servicio activo de la barbería autenticada. El ID debe ser mayor que cero. Un ID de otro local responde 404.")]
        [ProducesResponseType(
            typeof(ServicioRespuesta),
            StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType(
            typeof(string),
            StatusCodes.Status400BadRequest, "text/plain")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult ObtenerPorId(int id)
        {
            if (id <= 0)
            {
                return BadRequest("El ID debe ser mayor que cero.");
            }

            var servicio = _catalogo.BuscarPorId(id);

            if (servicio == null)
            {
                return NotFound();
            }

            return Ok(servicio);
        }

        [HttpPost]
        [Authorize(Roles = RolesUsuario.Administrador)]
        [EndpointSummary("Crear un servicio")]
        [EndpointDescription("Requiere Administrador. Crea un servicio activo y devuelve su ID y la cabecera Location para consultarlo. La duración se expresa en minutos estimados.")]
        [ProducesResponseType(
            typeof(CrearServicioRespuesta),
            StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType(
            typeof(ValidationProblemDetails),
            StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(void), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
        public IActionResult Crear([FromBody] CrearServicioSolicitud solicitud)
        {
            int id = _catalogo.Crear(solicitud);
            if (id <= 0)
                return Forbid();

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id },
                new CrearServicioRespuesta { Id = id });
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = RolesUsuario.Administrador)]
        [EndpointSummary("Actualizar un servicio activo")]
        [EndpointDescription("Requiere Administrador. Reemplaza nombre, precio y duración estimada de un servicio activo. Si el ID es inválido devuelve un mensaje; si falla el JSON devuelve los errores de validación.")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(void), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
        public IActionResult Actualizar(
            int id,
            [FromBody] ActualizarServicioSolicitud solicitud)
        {
            if (id <= 0)
            {
                return BadRequest("El ID debe ser mayor que cero.");
            }

            bool actualizado = _catalogo.Actualizar(id, solicitud);

            if (!actualizado)
            {
                return NotFound();
            }

            return NoContent();
        }



        [HttpDelete("{id:int}")]
        [Authorize(Roles = RolesUsuario.Administrador)]
        [EndpointSummary("Dar de baja un servicio")]
        [EndpointDescription(
            "Requiere Administrador. Marca el servicio como inactivo y conserva su registro y los turnos asociados. Devuelve 404 si no existe o ya estaba inactivo.")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(
            typeof(string),
            StatusCodes.Status400BadRequest, "text/plain")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(void), StatusCodes.Status403Forbidden)]
        public IActionResult DarDeBaja(int id)
        {
            if (id <= 0)
            {
                return BadRequest("El ID debe ser mayor que cero.");
            }

            bool dadoDeBaja = _catalogo.DarDeBaja(id);

            if (!dadoDeBaja)
            {
                return NotFound();
            }

            return NoContent();
        }


    }
}
