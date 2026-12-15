using System.Text.Json.Nodes;
using Barberia.Api.Controllers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Barberia.Api.Documentacion
{
    public class OperacionApiTransformer : IOpenApiOperationTransformer
    {
        public Task TransformAsync(
            OpenApiOperation operacion,
            OpenApiOperationTransformerContext contexto,
            CancellationToken cancelacion)
        {
            DocumentarSeguridad(operacion, contexto);
            DocumentarParametros(operacion);
            AgregarEjemploSolicitud(operacion, contexto);
            DocumentarCreacion(operacion);
            DocumentarErroresDeActualizacion(operacion, contexto);
            return Task.CompletedTask;
        }

        private static void DocumentarSeguridad(
            OpenApiOperation operacion,
            OpenApiOperationTransformerContext contexto)
        {
            var metadatos = contexto.Description.ActionDescriptor.EndpointMetadata;
            if (metadatos.OfType<IAllowAnonymous>().Any()
                || !metadatos.OfType<IAuthorizeData>().Any())
            {
                return;
            }

            operacion.Security = new List<OpenApiSecurityRequirement>
            {
                new()
                {
                    [new OpenApiSecuritySchemeReference(
                        JwtBearerDefaults.AuthenticationScheme, contexto.Document)] = new List<string>()
                }
            };
        }

        private static void DocumentarParametros(OpenApiOperation operacion)
        {
            foreach (var parametro in operacion.Parameters ?? [])
            {
                if (parametro is not OpenApiParameter concreto) continue;
                if (concreto.Name == "nombre")
                {
                    concreto.Description = "Filtro opcional por parte del nombre. Devuelve solo los servicios activos de la barbería autenticada.";
                    concreto.Example = JsonValue.Create("barba");
                }
                else if (concreto.Name == "id")
                {
                    concreto.Description = "Identificador del servicio, mayor que cero. No es su posición en el listado.";
                    concreto.Example = JsonValue.Create(1);
                }
            }
        }

        private static void AgregarEjemploSolicitud(
            OpenApiOperation operacion,
            OpenApiOperationTransformerContext contexto)
        {
            var contenidos = operacion.RequestBody?.Content;
            if (contenidos == null
                || !contenidos.TryGetValue("application/json", out var contenido)
                || contenido == null)
            {
                return;
            }

            bool esLogin = contexto.Description.ActionDescriptor is ControllerActionDescriptor accion
                && accion.ControllerTypeInfo.AsType() == typeof(AutenticacionController);

            contenido.Example = esLogin
                ? JsonNode.Parse("""{"email":"usuario@ejemplo.com","contrasena":"reemplazar-por-tu-clave"}""")
                : JsonNode.Parse("""{"nombre":"Servicio de prueba","precio":12000,"duracionMinutos":30}""");
        }

        private static void DocumentarCreacion(OpenApiOperation operacion)
        {
            if (operacion.Responses?.TryGetValue("201", out var respuesta) != true
                || respuesta is not OpenApiResponse creada)
            {
                return;
            }

            creada.Headers ??= new Dictionary<string, IOpenApiHeader>();
            creada.Headers["Location"] = new OpenApiHeader
            {
                Description = "Dirección para consultar el servicio recién creado con GET.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uri" }
            };
        }

        // PUT puede fallar por un ID inválido o por las validaciones del cuerpo JSON.
        private static void DocumentarErroresDeActualizacion(
            OpenApiOperation operacion,
            OpenApiOperationTransformerContext contexto)
        {
            if (contexto.Description.ActionDescriptor is not ControllerActionDescriptor accion
                || accion.ControllerTypeInfo.AsType() != typeof(ServiciosController)
                || accion.MethodInfo.Name != nameof(ServiciosController.Actualizar)
                || operacion.Responses?.TryGetValue("400", out var respuesta) != true
                || respuesta == null
                || respuesta.Content is not { } contenidos
                || !contenidos.TryGetValue("application/problem+json", out var validacion))
            {
                return;
            }

            contenidos["text/plain"] = new OpenApiMediaType
            {
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                Example = JsonValue.Create("El ID debe ser mayor que cero.")
            };
            contenidos["application/json"] = new OpenApiMediaType
            {
                Schema = new OpenApiSchema
                {
                    AnyOf = new List<IOpenApiSchema>
                    {
                        validacion.Schema!, new OpenApiSchema { Type = JsonSchemaType.String }
                    }
                }
            };
        }
    }
}
