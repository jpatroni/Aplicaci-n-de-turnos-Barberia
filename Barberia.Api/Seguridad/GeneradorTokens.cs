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


        private string ObtenerRol(int perfil)
        {
            switch (perfil)
            {
                case 1:
                    return RolesUsuario.Cliente;

                case 2:
                    return RolesUsuario.Administrador;

                case 3:
                    return RolesUsuario.Recepcionista;

                default:
                    throw new InvalidOperationException(
                        "El perfil de la cuenta no es válido.");
            }
        }


        private Claim[] CrearClaims(UsuarioAutenticacion usuario)
        {
            return new Claim[]
            {
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    usuario.Id.ToString(CultureInfo.InvariantCulture)),

                new Claim(
                    ClaimTypes.Role,
                    ObtenerRol(usuario.Perfil))
            };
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
