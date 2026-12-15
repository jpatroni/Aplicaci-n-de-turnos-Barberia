using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Barberia.Api.Servicios;
using Microsoft.AspNetCore.Authorization;

namespace Barberia.Api.Seguridad;

public sealed class BarberiaAutorizadaRequirement : IAuthorizationRequirement;

public sealed class BarberiaAutorizadaHandler(
    IConsultaUsuarios usuarios,
    ContextoBarberia contexto) : AuthorizationHandler<BarberiaAutorizadaRequirement>
{
    public const string Politica = "BarberiaAutorizada";
    public const string ClaimBarberia = "barberia_id";
    public const string ClaimVersion = "credential_version";

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext autorizacion,
        BarberiaAutorizadaRequirement requisito)
    {
        var principal = autorizacion.User;
        if (principal.Identity?.IsAuthenticated != true
            || !LeerIdUnico(principal, JwtRegisteredClaimNames.Sub, out int usuarioId)
            || !LeerIdUnico(principal, ClaimBarberia, out int barberiaId))
            return Task.CompletedTask;

        var roles = principal.FindAll(ClaimTypes.Role).ToArray();
        if (roles.Length != 1)
            return Task.CompletedTask;
        var versiones = principal.FindAll(ClaimVersion).ToArray();
        if (versiones.Length != 1 || !int.TryParse(versiones[0].Value, NumberStyles.None,
            CultureInfo.InvariantCulture, out int version) || version < 0)
            return Task.CompletedTask;

        // La cuenta, el local y su ficha deben seguir habilitados en SQL.
        // Un token anterior a un cambio de local o rol no conserva ese permiso.
        var usuario = usuarios.BuscarPorId(usuarioId, barberiaId);
        if (usuario == null || usuario.BarberiaId != barberiaId
            || usuario.Id != usuarioId || usuario.Perfil is < 1 or > 3 || usuario.VersionCredenciales != version
            || RolesUsuario.Obtener(usuario.Perfil) != roles[0].Value)
            return Task.CompletedTask;

        contexto.Establecer(barberiaId);
        autorizacion.Succeed(requisito);
        return Task.CompletedTask;
    }

    private static bool LeerIdUnico(ClaimsPrincipal usuario, string tipo, out int id)
    {
        id = 0;
        var claims = usuario.FindAll(tipo).ToArray();
        return claims.Length == 1
            && int.TryParse(claims[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out id)
            && id > 0;
    }
}
