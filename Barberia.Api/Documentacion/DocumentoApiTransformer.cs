using Barberia.Api.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Barberia.Api.Documentacion
{
    public class DocumentoApiTransformer : IOpenApiDocumentTransformer
    {
        private readonly ConfiguracionJwt _jwt;

        public DocumentoApiTransformer(IOptions<ConfiguracionJwt> opciones)
        {
            _jwt = opciones.Value;
        }

        public Task TransformAsync(
            OpenApiDocument documento,
            OpenApiDocumentTransformerContext contexto,
            CancellationToken cancelacion)
        {
            documento.Info.Title = "API de Barbería";
            documento.Info.Version = "v1";
            documento.Info.Description =
                "Consulta pública de servicios y administración de su catálogo. " +
                "Para modificar servicios, iniciá sesión con una cuenta Administrador, " +
                "copiá el token y pegalo en Authorize, sin agregar la palabra Bearer. " +
                $"Los tokens vencen a los {_jwt.ExpirationMinutes} minutos. " +
                "Los precios y las duraciones estimadas provienen del catálogo.";

            documento.Components ??= new OpenApiComponents();
            documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            documento.Components.SecuritySchemes[JwtBearerDefaults.AuthenticationScheme] =
                new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Pegá solamente el token devuelto por POST /api/autenticacion/login."
                };

            return Task.CompletedTask;
        }
    }
}
