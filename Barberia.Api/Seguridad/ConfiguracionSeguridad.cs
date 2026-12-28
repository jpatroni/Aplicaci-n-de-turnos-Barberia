using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;

namespace Barberia.Api.Seguridad
{
    public static class ConfiguracionSeguridad
    {
        public static IServiceCollection AgregarSeguridadJwt(
            this IServiceCollection servicios,
            IConfiguration configuracion)
        {
            servicios.AddOptions<ConfiguracionJwt>()
                .Bind(configuracion.GetSection("Jwt"))
                .ValidateDataAnnotations()
                .Validate(TieneClaveValida,
                    "Jwt:SigningKey debe ser Base64 con al menos 32 bytes aleatorios.")
                .ValidateOnStart();

            servicios.AddScoped<IGeneradorTokens, GeneradorTokens>();
            servicios.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();

            servicios.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<ConfiguracionJwt>>((opciones, jwt) =>
                    ConfigurarValidacion(opciones, jwt.Value));

            servicios.AddScoped<ContextoBarberia>();
            servicios.AddScoped<IAuthorizationHandler, BarberiaAutorizadaHandler>();
            servicios.AddAuthorization(opciones =>
            {
                var politica = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new BarberiaAutorizadaRequirement())
                    .Build();
                opciones.AddPolicy(BarberiaAutorizadaHandler.Politica, politica);
                opciones.DefaultPolicy = politica;
                opciones.FallbackPolicy = politica;
            });
            return servicios;
        }

        private static bool TieneClaveValida(ConfiguracionJwt configuracion)
        {
            if (string.IsNullOrWhiteSpace(configuracion.SigningKey))
            {
                return false;
            }

            try
            {
                return Convert.FromBase64String(configuracion.SigningKey).Length >= 32;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static void ConfigurarValidacion(
            JwtBearerOptions opciones,
            ConfiguracionJwt jwt)
        {
            opciones.MapInboundClaims = false;
            opciones.IncludeErrorDetails = false;
            opciones.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Convert.FromBase64String(jwt.SigningKey)),
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                ClockSkew = TimeSpan.Zero,
                NameClaimType = JwtRegisteredClaimNames.Sub,
                RoleClaimType = ClaimTypes.Role
            };
        }
    }
}
