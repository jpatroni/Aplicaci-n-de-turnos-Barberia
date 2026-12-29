using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Notificaciones
{
    public sealed class AutorizacionProgramadorAvisos
    {
        public byte[] HuellaFirma { get; }
        public DateTime VenceUtc { get; }
        internal AutorizacionProgramadorAvisos(byte[] huella, DateTime venceUtc)
        { HuellaFirma = huella; VenceUtc = venceUtc; }
    }

    public sealed class VerificadorQStash
    {
        private readonly ConfiguracionProgramadorAvisos configuracion;
        public VerificadorQStash(ConfiguracionProgramadorAvisos configuracion)
        { this.configuracion = configuracion ?? throw new ArgumentNullException(nameof(configuracion)); }

        public AutorizacionProgramadorAvisos? Verificar(string firma, byte[] cuerpo)
        {
            if (string.IsNullOrEmpty(firma) || firma.Length > 8192 || cuerpo == null || cuerpo.Length > 1024) return null;
            try
            {
                var parametros = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKeys = new[] { configuracion.ClaveActual, configuracion.ClaveSiguiente }
                        .Select(c => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(c))),
                    TryAllIssuerSigningKeys = true,
                    ValidateIssuer = true,
                    ValidIssuer = "Upstash",
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
                };
                var lector = new JwtSecurityTokenHandler { MapInboundClaims = false, MaximumTokenSizeInBytes = 8192 };
                var identidad = lector.ValidateToken(firma, parametros, out var token);
                if (!(token is JwtSecurityToken jwt) || !jwt.Payload.TryGetValue("sub", out var asunto) || !(asunto is string sub)
                    || !string.Equals(sub, configuracion.Destino.AbsoluteUri, StringComparison.Ordinal)
                    || identidad.FindFirst("nbf") == null
                    || token.ValidTo > DateTime.UtcNow.AddMinutes(10)) return null;
                using (var sha = SHA256.Create())
                {
                    string huellaCuerpo = Base64UrlEncoder.Encode(sha.ComputeHash(cuerpo));
                    if (!jwt.Payload.TryGetValue("body", out var cuerpoDeclarado) || !(cuerpoDeclarado is string declarada)
                        || !string.Equals(huellaCuerpo, declarada.TrimEnd('='), StringComparison.Ordinal)) return null;
                    return new AutorizacionProgramadorAvisos(sha.ComputeHash(Encoding.UTF8.GetBytes(firma)),
                        DateTime.SpecifyKind(token.ValidTo, DateTimeKind.Utc));
                }
            }
            catch (SecurityTokenException) { return null; }
            catch (ArgumentException) { return null; }
        }
    }
}
