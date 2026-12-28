using Barberia.Api.Modelos;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;

namespace Barberia.Api.Seguridad
{
    public class GeneradorTokens : IGeneradorTokens
    {
        private readonly ConfiguracionJwt _configuracion;

        public GeneradorTokens(IOptions<ConfiguracionJwt> opciones)
        {
            _configuracion = opciones.Value;
        }

        public string Generar(UsuarioAutenticacion usuario)
        {
            if (usuario.Id <= 0
                || (usuario.Perfil == 4 ? usuario.BarberiaId.HasValue : usuario.BarberiaId is not > 0))
                throw new InvalidOperationException("La cuenta no tiene un contexto válido para generar un token.");

            DateTime ahora = DateTime.UtcNow;

            var token = new JwtSecurityToken(
                issuer: _configuracion.Issuer,
                audience: _configuracion.Audience,
                claims: CrearClaims(usuario),
                notBefore: ahora,
                expires: ahora.AddMinutes(_configuracion.ExpirationMinutes),
                signingCredentials: CrearCredencialesFirma());

            return new JwtSecurityTokenHandler().WriteToken(token);
        }


        private List<Claim> CrearClaims(UsuarioAutenticacion usuario)
        {
            var claims = new List<Claim>
            {
                new Claim(BarberiaAutorizadaHandler.ClaimVersion,
                    usuario.VersionCredenciales.ToString(CultureInfo.InvariantCulture)),
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    usuario.Id.ToString(CultureInfo.InvariantCulture)),

                new Claim(
                    ClaimTypes.Role,
                    RolesUsuario.Obtener(usuario.Perfil)
                        ?? throw new InvalidOperationException("El perfil de la cuenta no es válido."))
            };

            if (usuario.BarberiaId is int barberiaId)
                claims.Add(new Claim(BarberiaAutorizadaHandler.ClaimBarberia,
                    barberiaId.ToString(CultureInfo.InvariantCulture)));

            return claims;
        }
        private SigningCredentials CrearCredencialesFirma()
        {
            byte[] bytes = Convert.FromBase64String(
                _configuracion.SigningKey);

            var clave = new SymmetricSecurityKey(bytes);

            return new SigningCredentials(
                clave,
                SecurityAlgorithms.HmacSha256);
        }


    }
}
