using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Barberia.Api.Dtos;
using Xunit;

namespace Barberia.Api.Tests;

public class DocumentacionOpenApiTests
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DocumentoDistingueLasOperacionesPublicasYProtegidas()
    {
        using var api = new ApiDePrueba(documentacion: true);
        using var cliente = api.CrearCliente();
        using var documento = await LeerDocumento(cliente);
        var raiz = documento.RootElement;
        var esquema = raiz.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", esquema.GetProperty("type").GetString());
        Assert.Equal("bearer", esquema.GetProperty("scheme").GetString());

        foreach (var ruta in raiz.GetProperty("paths").EnumerateObject())
        {
            Assert.DoesNotContain("WeatherForecast", ruta.Name);
            foreach (var operacion in ruta.Value.EnumerateObject())
            {
                bool requiereToken = operacion.Value.TryGetProperty("security", out var seguridad)
                    && seguridad.GetArrayLength() > 0;
                bool servicioProtegido = ruta.Name.StartsWith("/api/servicios");
                Assert.Equal(servicioProtegido, requiereToken);
                Assert.True(operacion.Value.TryGetProperty("summary", out _));
                Assert.True(operacion.Value.TryGetProperty("description", out _));
                if (requiereToken)
                    Assert.True(seguridad[0].TryGetProperty("Bearer", out _));
            }
        }
    }

    [Theory]
    [InlineData("GET", "/api/servicios", "cliente", "normal", 200)]
    [InlineData("GET", "/api/servicios/1", "cliente", "normal", 200)]
    [InlineData("GET", "/api/servicios/0", "cliente", "normal", 400)]
    [InlineData("GET", "/api/servicios/999999", "cliente", "normal", 404)]
    [InlineData("GET", "/api/servicios", "", "normal", 401)]
    [InlineData("GET", "/api/servicios/1", "", "normal", 401)]
    [InlineData("POST", "/api/servicios", "admin", "ejemplo", 201)]
    [InlineData("POST", "/api/servicios", "admin", "invalido", 400)]
    [InlineData("POST", "/api/servicios", "", "normal", 401)]
    [InlineData("POST", "/api/servicios", "cliente", "normal", 403)]
    [InlineData("POST", "/api/servicios", "admin", "texto", 415)]
    [InlineData("PUT", "/api/servicios/1", "admin", "ejemplo", 204)]
    [InlineData("PUT", "/api/servicios/0", "admin", "normal", 400)]
    [InlineData("PUT", "/api/servicios/0", "admin", "id-json", 400)]
    [InlineData("PUT", "/api/servicios/1", "admin", "invalido", 400)]
    [InlineData("PUT", "/api/servicios/999999", "admin", "normal", 404)]
    [InlineData("DELETE", "/api/servicios/1", "admin", "normal", 204)]
    [InlineData("DELETE", "/api/servicios/0", "admin", "normal", 400)]
    [InlineData("DELETE", "/api/servicios/999999", "admin", "normal", 404)]
    [InlineData("POST", "/api/autenticacion/login", "", "login", 200)]
    [InlineData("POST", "/api/autenticacion/login", "", "ejemplo", 401)]
    [InlineData("POST", "/api/autenticacion/login", "", "invalido", 400)]
    [InlineData("POST", "/api/autenticacion/login", "", "texto", 415)]
    public async Task RespuestaRealCoincideConLoPublicado(
        string metodo, string ruta, string cuenta, string cuerpo, int estadoEsperado)
    {
        using var api = new ApiDePrueba(documentacion: true);
        using var cliente = api.CrearCliente();
        using var documento = await LeerDocumento(cliente);
        var operacion = ObtenerOperacion(documento.RootElement, metodo, ruta);
        using var solicitud = CrearSolicitud(metodo, ruta, cuerpo, operacion);
        if (cuenta != "")
            solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Ingresar(cliente, cuenta));

        using var respuesta = await cliente.SendAsync(solicitud, Cancelacion);
        Assert.Equal(estadoEsperado, (int)respuesta.StatusCode);
        await ComprobarFormatoPublicado(operacion, respuesta);
        if (respuesta.StatusCode == HttpStatusCode.Created)
            await ComprobarDireccionCreada(cliente, operacion, respuesta);
    }

    [Fact]
    public async Task EsquemasIncluyenLasValidacionesYEjemplosSinSecretos()
    {
        using var api = new ApiDePrueba(documentacion: true);
        using var cliente = api.CrearCliente();
        using var documento = await LeerDocumento(cliente);
        var raiz = documento.RootElement;
        var esquemas = raiz.GetProperty("components").GetProperty("schemas");
        foreach (string nombre in new[] { "CrearServicioSolicitud", "ActualizarServicioSolicitud" })
        {
            var esquema = esquemas.GetProperty(nombre);
            Assert.Contains(esquema.GetProperty("required").EnumerateArray(), p => p.GetString() == "precio");
            Assert.Equal(0m, esquema.GetProperty("properties").GetProperty("precio")
                .GetProperty("exclusiveMinimum").GetDecimal());
        }
        string texto = raiz.GetRawText();
        Assert.DoesNotContain(api.Jwt.SigningKey, texto);
        Assert.DoesNotContain("PasswordHash", texto);
        Assert.DoesNotContain("SigningKey", texto);
    }

    [Fact]
    public async Task SwaggerCargaYLaDocumentacionSoloSePublicaEnDesarrollo()
    {
        using var api = new ApiDePrueba(documentacion: true);
        using var cliente = api.CrearCliente();
        using var respuesta = await cliente.GetAsync("/swagger/index.html", Cancelacion);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("swagger-ui", await respuesta.Content.ReadAsStringAsync(Cancelacion));

        using var apiSinDocumentacion = new ApiDePrueba();
        using var clienteSinDocumentacion = apiSinDocumentacion.CrearCliente();
        clienteSinDocumentacion.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await Ingresar(clienteSinDocumentacion, "cliente"));
        Assert.Equal(HttpStatusCode.NotFound,
            (await clienteSinDocumentacion.GetAsync("/openapi/v1.json", Cancelacion)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clienteSinDocumentacion.GetAsync("/swagger/index.html", Cancelacion)).StatusCode);
    }

    private static async Task<JsonDocument> LeerDocumento(HttpClient cliente)
    {
        string texto = await cliente.GetStringAsync("/openapi/v1.json", Cancelacion);
        return JsonDocument.Parse(texto);
    }

    private static JsonElement ObtenerOperacion(JsonElement documento, string metodo, string ruta)
    {
        string plantilla = ruta.StartsWith("/api/servicios/") ? "/api/servicios/{id}" : ruta;
        return documento.GetProperty("paths").GetProperty(plantilla)
            .GetProperty(metodo.ToLowerInvariant());
    }

    private static HttpRequestMessage CrearSolicitud(
        string metodo, string ruta, string cuerpo, JsonElement operacion)
    {
        var solicitud = new HttpRequestMessage(new HttpMethod(metodo), ruta);
        if (metodo is not ("POST" or "PUT")) return solicitud;
        if (cuerpo == "ejemplo")
        {
            string ejemplo = operacion.GetProperty("requestBody").GetProperty("content")
                .GetProperty("application/json").GetProperty("example").GetRawText();
            solicitud.Content = new StringContent(ejemplo, Encoding.UTF8, "application/json");
        }
        else if (cuerpo == "texto")
            solicitud.Content = new StringContent("texto", Encoding.UTF8, "text/plain");
        else if (ruta.EndsWith("/login"))
            solicitud.Content = JsonContent.Create(cuerpo == "invalido"
                ? new IniciarSesionSolicitud()
                : new IniciarSesionSolicitud { Email = "admin@example.com", Contrasena = "ClaveDePrueba" });
        else
            solicitud.Content = JsonContent.Create(new
            {
                nombre = cuerpo == "invalido" ? "" : "Servicio de prueba",
                precio = cuerpo == "invalido" ? 0 : 12000,
                duracionMinutos = cuerpo == "invalido" ? 0 : 30
            });
        if (cuerpo == "id-json") solicitud.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return solicitud;
    }

    private static async Task<string> Ingresar(HttpClient cliente, string cuenta)
    {
        using var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud { Email = cuenta + "@example.com", Contrasena = "ClaveDePrueba" }, Cancelacion);
        respuesta.EnsureSuccessStatusCode();
        var ingreso = await respuesta.Content.ReadFromJsonAsync<IniciarSesionRespuesta>(cancellationToken: Cancelacion);
        Assert.NotNull(ingreso);
        return ingreso.Token;
    }

    private static async Task ComprobarFormatoPublicado(JsonElement operacion, HttpResponseMessage respuesta)
    {
        var documentada = operacion.GetProperty("responses")
            .GetProperty(((int)respuesta.StatusCode).ToString(CultureInfo.InvariantCulture));
        byte[] cuerpo = await respuesta.Content.ReadAsByteArrayAsync(Cancelacion);
        if (cuerpo.Length == 0)
        {
            Assert.False(documentada.TryGetProperty("content", out _));
            return;
        }
        string? tipo = respuesta.Content.Headers.ContentType?.MediaType;
        Assert.NotNull(tipo);
        Assert.True(documentada.GetProperty("content").TryGetProperty(tipo, out _),
            $"La respuesta {respuesta.StatusCode} tiene un formato no publicado: {tipo}.");
    }

    private static async Task ComprobarDireccionCreada(
        HttpClient cliente, JsonElement operacion, HttpResponseMessage respuesta)
    {
        Assert.True(operacion.GetProperty("responses").GetProperty("201")
            .GetProperty("headers").TryGetProperty("Location", out _));
        Assert.NotNull(respuesta.Headers.Location);
        var creado = await respuesta.Content.ReadFromJsonAsync<CrearServicioRespuesta>(cancellationToken: Cancelacion);
        cliente.DefaultRequestHeaders.Authorization = respuesta.RequestMessage!.Headers.Authorization;
        var servicio = await cliente.GetFromJsonAsync<ServicioRespuesta>(respuesta.Headers.Location, Cancelacion);
        Assert.NotNull(creado);
        Assert.NotNull(servicio);
        Assert.Equal(creado.Id, servicio.Id);
    }
}
