using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Barberia.Api.Dtos;
using Barberia.Api.Seguridad;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Barberia.Api.Tests;

public class AutenticacionJwtTests
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("admin@example.com", RolesUsuario.Administrador)]
    [InlineData("cliente@example.com", RolesUsuario.Cliente)]
    [InlineData("recepcion@example.com", RolesUsuario.Recepcionista)]
    public async Task LoginDevuelveTokenFirmadoConElRolDeLaCuenta(string email, string rol)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud { Email = email, Contrasena = "ClaveDePrueba" }, Cancelacion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var ingreso = await respuesta.Content.ReadFromJsonAsync<IniciarSesionRespuesta>(cancellationToken: Cancelacion);
        Assert.NotNull(ingreso);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(ingreso.Token);
        Assert.Equal(api.Jwt.Issuer, token.Issuer);
        Assert.Contains(api.Jwt.Audience, token.Audiences);
        Assert.Contains(token.Claims, c => c.Type == ClaimTypes.Role && c.Value == rol);
        Assert.Equal(ingreso.Id.ToString(), token.Subject);
        Assert.Equal(1, ingreso.BarberiaId);
        Assert.Contains(token.Claims, c => c.Type == BarberiaAutorizadaHandler.ClaimBarberia && c.Value == "1");
        Assert.InRange(token.ValidTo - DateTime.UtcNow, TimeSpan.FromMinutes(29), TimeSpan.FromMinutes(31));
        Assert.DoesNotContain("HASH_INTERNO", await respuesta.Content.ReadAsStringAsync(Cancelacion));
        Assert.DoesNotContain(token.Claims, c => c.Type.Contains("Password", StringComparison.OrdinalIgnoreCase));
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("noexiste@example.com", "ClaveDePrueba")]
    [InlineData("admin@example.com", "Incorrecta")]
    public async Task LoginIncorrectoResponde401SinRevelarLaCuenta(string email, string contrasena)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud { Email = email, Contrasena = contrasena }, Cancelacion);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Contains("El correo o la contraseña no son correctos.",
            await respuesta.Content.ReadAsStringAsync(Cancelacion));
    }

    [Fact]
    public async Task LoginSinDatosValidosResponde400()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud(), Cancelacion);
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task ConsultarServiciosSinTokenResponde401()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/servicios", Cancelacion)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/servicios/1", Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/servicios")]
    [InlineData("PUT", "/api/servicios/1")]
    [InlineData("DELETE", "/api/servicios/1")]
    public async Task ModificarSinTokenResponde401(string metodo, string ruta)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        using var solicitud = CrearSolicitud(metodo, ruta);
        var respuesta = await cliente.SendAsync(solicitud, Cancelacion);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Contains(respuesta.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }

    [Theory]
    [InlineData("POST", "/api/servicios", "cliente@example.com")]
    [InlineData("PUT", "/api/servicios/1", "cliente@example.com")]
    [InlineData("DELETE", "/api/servicios/1", "cliente@example.com")]
    [InlineData("POST", "/api/servicios", "recepcion@example.com")]
    [InlineData("PUT", "/api/servicios/1", "recepcion@example.com")]
    [InlineData("DELETE", "/api/servicios/1", "recepcion@example.com")]
    public async Task OtrosPerfilesNoPuedenModificar(string metodo, string ruta, string email)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string token = await Ingresar(cliente, email);
        using var solicitud = CrearSolicitud(metodo, ruta, token);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.SendAsync(solicitud, Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/servicios", HttpStatusCode.Created)]
    [InlineData("PUT", "/api/servicios/1", HttpStatusCode.NoContent)]
    [InlineData("DELETE", "/api/servicios/1", HttpStatusCode.NoContent)]
    public async Task AdministradorPuedeModificar(string metodo, string ruta, HttpStatusCode esperado)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string token = await Ingresar(cliente, "admin@example.com");
        using var solicitud = CrearSolicitud(metodo, ruta, token);
        var respuesta = await cliente.SendAsync(solicitud, Cancelacion);
        Assert.Equal(esperado, respuesta.StatusCode);
        if (metodo == "POST") Assert.NotNull(respuesta.Headers.Location);
    }

    [Theory]
    [InlineData("expirado")]
    [InlineData("firma")]
    [InlineData("emisor")]
    [InlineData("audiencia")]
    [InlineData("sin-vencimiento")]
    [InlineData("algoritmo")]
    [InlineData("sin-firma")]
    [InlineData("texto-invalido")]
    public async Task TokenInvalidoResponde401(string caso)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        using var solicitud = CrearSolicitud("POST", "/api/servicios", CrearTokenInvalido(api.Jwt, caso));
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.SendAsync(solicitud, Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData("Issuer")]
    [InlineData("Audience")]
    [InlineData("ExpirationMinutes")]
    [InlineData("SigningKey")]
    [InlineData("Base64")]
    [InlineData("ClaveCorta")]
    public async Task ConfiguracionInvalidaImpideArrancar(string caso)
    {
        using var api = new ApiDePrueba();
        switch (caso)
        {
            case "Issuer": api.Jwt.Issuer = ""; break;
            case "Audience": api.Jwt.Audience = ""; break;
            case "ExpirationMinutes": api.Jwt.ExpirationMinutes = 0; break;
            case "SigningKey": api.Jwt.SigningKey = ""; break;
            case "Base64": api.Jwt.SigningKey = "!"; break;
            case "ClaveCorta": api.Jwt.SigningKey = Convert.ToBase64String(new byte[31]); break;
        }
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = api.Jwt.Issuer,
            ["Jwt:Audience"] = api.Jwt.Audience,
            ["Jwt:ExpirationMinutes"] = api.Jwt.ExpirationMinutes.ToString(),
            ["Jwt:SigningKey"] = api.Jwt.SigningKey
        });
        builder.Services.AgregarSeguridadJwt(builder.Configuration);
        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(Cancelacion));
    }

    [Fact]
    public async Task AlterarElRolDelTokenNoPermiteEscalarPermisos()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string token = await Ingresar(cliente, "cliente@example.com");
        string[] partes = token.Split('.');
        string contenido = Base64UrlEncoder.Decode(partes[1]);
        partes[1] = Base64UrlEncoder.Encode(contenido.Replace("\"Cliente\"", "\"Administrador\""));
        using var solicitud = CrearSolicitud("POST", "/api/servicios", string.Join('.', partes));
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.SendAsync(solicitud, Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/servicios")]
    [InlineData("PUT", "/api/servicios/1")]
    public async Task AdministradorConDatosInvalidosRecibe400(string metodo, string ruta)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string token = await Ingresar(cliente, "admin@example.com");
        using var solicitud = CrearSolicitud(metodo, ruta, token);
        solicitud.Content = JsonContent.Create(new { nombre = "", precio = 0, duracionMinutos = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.SendAsync(solicitud, Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task AdministradorConIdInexistenteRecibe404(string metodo)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string token = await Ingresar(cliente, "admin@example.com");
        using var solicitud = CrearSolicitud(metodo, "/api/servicios/999999", token);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.SendAsync(solicitud, Cancelacion)).StatusCode);
    }

    private static async Task<string> Ingresar(HttpClient cliente, string email)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud { Email = email, Contrasena = "ClaveDePrueba" }, Cancelacion);
        respuesta.EnsureSuccessStatusCode();
        var ingreso = await respuesta.Content.ReadFromJsonAsync<IniciarSesionRespuesta>(cancellationToken: Cancelacion);
        Assert.NotNull(ingreso);
        return ingreso.Token;
    }

    private static HttpRequestMessage CrearSolicitud(string metodo, string ruta, string? token = null)
    {
        var solicitud = new HttpRequestMessage(new HttpMethod(metodo), ruta);
        if (metodo is "POST" or "PUT")
            solicitud.Content = JsonContent.Create(new
            {
                nombre = "Servicio de prueba", precio = 12000, duracionMinutos = 30
            });
        if (token != null) solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return solicitud;
    }

    private static string CrearTokenInvalido(ConfiguracionJwt jwt, string caso)
    {
        if (caso == "texto-invalido") return "esto-no-es-un-jwt";
        byte[] clave = caso == "firma"
            ? RandomNumberGenerator.GetBytes(64) : Convert.FromBase64String(jwt.SigningKey);
        var firma = caso == "sin-firma" ? null : new SigningCredentials(
            new SymmetricSecurityKey(clave),
            caso == "algoritmo" ? SecurityAlgorithms.HmacSha512 : SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: caso == "emisor" ? "OtroEmisor" : jwt.Issuer,
            audience: caso == "audiencia" ? "OtraAudiencia" : jwt.Audience,
            claims: new[] { new Claim("sub", "2"), new Claim(ClaimTypes.Role, RolesUsuario.Administrador) },
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: caso == "sin-vencimiento" ? null : caso == "expirado"
                ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddMinutes(30),
            signingCredentials: firma);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
