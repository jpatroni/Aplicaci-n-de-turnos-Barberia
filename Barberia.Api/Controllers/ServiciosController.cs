using Microsoft.AspNetCore.Mvc;
using Barberia.Api.Servicios;
using Barberia.Api.Dtos;
using Barberia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;


namespace Barberia.Api.Controllers
{
    [ApiController]
    [Route("api/servicios")]

    public class ServiciosController : ControllerBase

    {

        private readonly ICatalogoServicios _catalogo;

        public ServiciosController(ICatalogoServicios catalogo)
        {
            _catalogo = catalogo;
        }

        [HttpGet]
        public IActionResult Obtener([FromQuery] string? nombre = null)
        {
            var servicios = _catalogo.BuscarPorNombre(nombre);

            return Ok(servicios);
        }


        [HttpGet("{id:int}")]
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
        public IActionResult Crear([FromBody] CrearServicioSolicitud solicitud)
        {
            int id = _catalogo.Crear(solicitud);

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id },
                new { id });
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = RolesUsuario.Administrador)]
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
