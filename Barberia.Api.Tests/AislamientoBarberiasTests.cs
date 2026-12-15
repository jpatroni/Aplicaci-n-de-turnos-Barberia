using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Barberia.Api.Dtos;
using Barberia.Api.Infraestructura;
using Barberia.Api.Seguridad;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Barberia.Api.Tests;

public class AislamientoBarberiasTests
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("admin@example.com", 1)]
    [InlineData("cliente@example.com", 1)]
    [InlineData("recepcion@example.com", 1)]
    [InlineData("admin-b@example.com", 2)]
    [InlineData("cliente-b@example.com", 2)]
    [InlineData("recepcion-b@example.com", 2)]
    public async Task CadaPerfilConsultaSoloSuCatalogo(string email, int servicioPropio)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        await Ingresar(cliente, email);
        using var respuesta = await cliente.GetAsync("/api/servicios", Cancelacion);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
        var servicios = await respuesta.Content.ReadFromJsonAsync<List<ServicioRespuesta>>(cancellationToken: Cancelacion);
        Assert.Equal(servicioPropio, Assert.Single(servicios!).Id);
    }

    [Theory]
    [InlineData("GET", "admin@example.com", 2)]
    [InlineData("PUT", "admin@example.com", 2)]
    [InlineData("DELETE", "admin@example.com", 2)]
    [InlineData("GET", "admin-b@example.com", 1)]
    [InlineData("PUT", "admin-b@example.com", 1)]
    [InlineData("DELETE", "admin-b@example.com", 1)]
    public async Task IdAjenoResponde404YConservaLosDatos(string metodo, string email, int idAjeno)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        await Ingresar(cliente, email);
        using var solicitud = new HttpRequestMessage(new HttpMethod(metodo), $"/api/servicios/{idAjeno}");
        if (metodo == "PUT") solicitud.Content = JsonContent.Create(new { nombre = "Cambio ajeno", precio = 123, duracionMinutos = 60 });
        using var respuesta = await cliente.SendAsync(solicitud, Cancelacion);
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);

        await Ingresar(cliente, idAjeno == 1 ? "admin@example.com" : "admin-b@example.com");
        var original = await cliente.GetFromJsonAsync<ServicioRespuesta>($"/api/servicios/{idAjeno}", Cancelacion);
        Assert.Equal(idAjeno == 1 ? "Servicio de prueba" : "Servicio de otro local", original!.Nombre);
    }

    [Fact]
    public async Task CamposHeadersYQueryNoSustituyenLaBarberiaDelToken()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        await Ingresar(cliente, "admin@example.com");
        cliente.DefaultRequestHeaders.Add("X-Barberia-Id", "2");
        using var respuesta = await cliente.PostAsJsonAsync("/api/servicios?barberiaId=2",
            new { nombre = "Servicio propio nuevo", precio = 12000, duracionMinutos = 30, barberiaId = 2, perfil = 4 }, Cancelacion);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creado = await respuesta.Content.ReadFromJsonAsync<CrearServicioRespuesta>(cancellationToken: Cancelacion);
        Assert.NotNull(creado);
        Assert.NotNull(await cliente.GetFromJsonAsync<ServicioRespuesta>($"/api/servicios/{creado.Id}", Cancelacion));
        await Ingresar(cliente, "admin-b@example.com");
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/servicios/{creado.Id}", Cancelacion)).StatusCode);
    }

    [Fact]
    public async Task FiltrarPorNombreNoBuscaEnOtroLocal()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        await Ingresar(cliente, "admin@example.com");
        var servicios = await cliente.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios?nombre=otro", Cancelacion);
        Assert.Empty(servicios!);
    }

    [Theory]
    [InlineData("sin-barberia")]
    [InlineData("barberia-cero")]
    [InlineData("barberia-negativa")]
    [InlineData("barberia-texto")]
    [InlineData("barberia-duplicada")]
    [InlineData("sin-usuario")]
    [InlineData("usuario-desconocido")]
    [InlineData("usuario-duplicado")]
    [InlineData("rol-duplicado")]
    [InlineData("barberia-ajena")]
    public async Task ClaimsFirmadosPeroIncoherentesNoConcedenAcceso(string caso)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "2"),
            new(ClaimTypes.Role, RolesUsuario.Administrador),
            new(BarberiaAutorizadaHandler.ClaimBarberia, "1"),
            new(BarberiaAutorizadaHandler.ClaimVersion, "0")
        };
        string tipo = caso.Contains("usuario") ? JwtRegisteredClaimNames.Sub : BarberiaAutorizadaHandler.ClaimBarberia;
        if (caso.StartsWith("sin-")) claims.RemoveAll(c => c.Type == tipo);
        else if (caso.EndsWith("duplicada")) claims.Add(new Claim(tipo, "2"));
        else if (caso == "usuario-duplicado") claims.Add(new Claim(tipo, "2"));
        else if (caso == "rol-duplicado") claims.Add(new Claim(ClaimTypes.Role, RolesUsuario.Cliente));
        else
        {
            claims.RemoveAll(c => c.Type == tipo);
            claims.Add(new Claim(tipo, caso switch
            {
                "barberia-cero" => "0", "barberia-negativa" => "-1", "barberia-texto" => "local",
                "usuario-desconocido" => "999", _ => "2"
            }));
        }
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Firmar(api.Jwt, claims));
        var esperado = caso == "usuario-duplicado" ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden;
        Assert.Equal(esperado, (await cliente.GetAsync("/api/servicios", Cancelacion)).StatusCode);
    }

    [Fact]
    public async Task AlterarLaBarberiaDeUnTokenInvalidaSuFirma()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string original = await Ingresar(cliente, "admin@example.com");
        string[] partes = original.Split('.');
        partes[1] = Base64UrlEncoder.Encode(Base64UrlEncoder.Decode(partes[1]).Replace("\"barberia_id\":\"1\"", "\"barberia_id\":\"2\""));
        Assert.NotEqual(original, string.Join('.', partes));
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", string.Join('.', partes));
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/servicios", Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData("cuenta")]
    [InlineData("barberia")]
    [InlineData("cambio-local")]
    [InlineData("cambio-rol")]
    [InlineData("cambio-clave")]
    public async Task UnTokenAnteriorNoConservaAccesoTrasUnCambioDeCuenta(string cambio)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        await Ingresar(cliente, "admin@example.com");
        switch (cambio)
        {
            case "cuenta": api.Cuentas.Desactivar(2); break;
            case "barberia": api.Cuentas.DesactivarBarberia(1); break;
            case "cambio-local": api.Cuentas.Obtener(2).BarberiaId = 2; break;
            case "cambio-rol": api.Cuentas.Obtener(2).Perfil = 1; break;
            case "cambio-clave": api.Cuentas.Obtener(2).VersionCredenciales++; break;
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/servicios", Cancelacion)).StatusCode);
    }

    [Fact]
    public async Task LoginNuevoEmiteLaVersionActualDeCredenciales()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        await Ingresar(cliente, "admin@example.com");
        api.Cuentas.Obtener(2).VersionCredenciales++;
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/servicios", Cancelacion)).StatusCode);
        string token = await Ingresar(cliente, "admin@example.com");
        Assert.Equal("1", new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.Single(c => c.Type == BarberiaAutorizadaHandler.ClaimVersion).Value);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/servicios", Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData("sin")]
    [InlineData("duplicada")]
    [InlineData("negativa")]
    [InlineData("texto")]
    public async Task VersionDeCredencialesInvalidaNoConcedeAcceso(string caso)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "2"), new(ClaimTypes.Role, RolesUsuario.Administrador),
            new(BarberiaAutorizadaHandler.ClaimBarberia, "1")
        };
        if (caso != "sin") claims.Add(new(BarberiaAutorizadaHandler.ClaimVersion, caso == "negativa" ? "-1" : caso == "texto" ? "x" : "0"));
        if (caso == "duplicada") claims.Add(new(BarberiaAutorizadaHandler.ClaimVersion, "1"));
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Firmar(api.Jwt, claims));
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/servicios", Cancelacion)).StatusCode);
    }

    [Fact]
    public async Task TotalManagerGlobalNoRecibeUnaBarberiaImplicita()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string token = await Ingresar(cliente, "totalmanager@example.com");
        Assert.DoesNotContain(new JwtSecurityTokenHandler().ReadJwtToken(token).Claims,
            c => c.Type == BarberiaAutorizadaHandler.ClaimBarberia);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/servicios?barberiaId=1", Cancelacion)).StatusCode);
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(1, 0)]
    [InlineData(2, null)]
    [InlineData(4, 1)]
    [InlineData(99, 1)]
    public async Task LoginNoEmiteTokensParaCuentasConContextoInvalido(int perfil, int? barberiaId)
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        api.Cuentas.Obtener(2).Perfil = perfil;
        api.Cuentas.Obtener(2).BarberiaId = barberiaId;
        using var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud { Email = "admin@example.com", Contrasena = "ClaveDePrueba" }, Cancelacion);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.DoesNotContain("token", await respuesta.Content.ReadAsStringAsync(Cancelacion), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ElContextoEsIndependienteEntrePeticionesConcurrentes()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        string tokenA = await Ingresar(cliente, "cliente@example.com");
        string tokenB = await Ingresar(cliente, "cliente-b@example.com");
        cliente.DefaultRequestHeaders.Authorization = null;
        await Task.WhenAll(Enumerable.Range(0, 16).Select(async i =>
        {
            using var solicitud = new HttpRequestMessage(HttpMethod.Get, "/api/servicios");
            solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", i % 2 == 0 ? tokenA : tokenB);
            using var respuesta = await cliente.SendAsync(solicitud, Cancelacion);
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var servicios = await respuesta.Content.ReadFromJsonAsync<List<ServicioRespuesta>>(cancellationToken: Cancelacion);
            Assert.Equal(i % 2 == 0 ? 1 : 2, Assert.Single(servicios!).Id);
        }));
    }

    [Theory]
    [InlineData("listar")]
    [InlineData("id")]
    [InlineData("nombre")]
    [InlineData("crear")]
    [InlineData("actualizar")]
    [InlineData("baja")]
    public void SqlNoSePuedeInvocarSinContextoAutorizado(string operacion)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:BarberiaDB"] = "Server=servidor-inaccesible;Database=sin-contexto;Integrated Security=True;Connect Timeout=1"
        }).Build();
        var consulta = new ConsultaServiciosSql(new ConexionSql(config), new ContextoBarberia());
        Assert.Throws<InvalidOperationException>(() =>
        {
            switch (operacion)
            {
                case "listar": consulta.ListarActivos(); break;
                case "id": consulta.BuscarPorId(1); break;
                case "nombre": consulta.BuscarPorNombre("barba"); break;
                case "crear": consulta.Crear(new CrearServicioSolicitud()); break;
                case "actualizar": consulta.Actualizar(1, new ActualizarServicioSolicitud()); break;
                default: consulta.DarDeBaja(1); break;
            }
        });
    }

    internal static async Task<string> Ingresar(HttpClient cliente, string email)
    {
        using var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud { Email = email, Contrasena = "ClaveDePrueba" }, Cancelacion);
        respuesta.EnsureSuccessStatusCode();
        var ingreso = await respuesta.Content.ReadFromJsonAsync<IniciarSesionRespuesta>(cancellationToken: Cancelacion);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ingreso!.Token);
        return ingreso.Token;
    }

    private static string Firmar(ConfiguracionJwt jwt, IEnumerable<Claim> claims) => new JwtSecurityTokenHandler().WriteToken(
        new JwtSecurityToken(jwt.Issuer, jwt.Audience, claims, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5),
            new SigningCredentials(new SymmetricSecurityKey(Convert.FromBase64String(jwt.SigningKey)), SecurityAlgorithms.HmacSha256)));
}
