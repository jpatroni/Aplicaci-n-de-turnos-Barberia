using Barberia.Api.Validaciones;
using Barberia.Api.Dtos;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Barberia.Api.Documentacion
{
    public class ReglasEsquemaTransformer : IOpenApiSchemaTransformer
    {
        public Task TransformAsync(
            OpenApiSchema esquema,
            OpenApiSchemaTransformerContext contexto,
            CancellationToken cancelacion)
        {
            if (contexto.JsonTypeInfo.Type == typeof(CrearServicioSolicitud)
                || contexto.JsonTypeInfo.Type == typeof(ActualizarServicioSolicitud))
            {
                esquema.Required ??= new HashSet<string>();
                esquema.Required.UnionWith(new[] { "nombre", "precio", "duracionMinutos" });
            }

            // OpenAPI no interpreta automáticamente nuestra validación personalizada.
            if (contexto.JsonPropertyInfo?.AttributeProvider?
                .IsDefined(typeof(MayorQueCeroAttribute), true) == true)
            {
                esquema.ExclusiveMinimum = "0";
            }

            return Task.CompletedTask;
        }
    }
}
