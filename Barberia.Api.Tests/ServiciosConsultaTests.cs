using Xunit;
using System.Net;
using System.Net.Http.Json;
using Barberia.Api.Dtos;
using System.Net.Http.Headers;

namespace Barberia.Api.Tests;

public class ServiciosConsultaTests
{
    [Fact]
    public async Task BuscarNombreInexistenteDevuelveListaVacia()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();
        var login = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new IniciarSesionSolicitud { Email = "cliente@example.com", Contrasena = "ClaveDePrueba" },
            TestContext.Current.CancellationToken);
        login.EnsureSuccessStatusCode();
        var ingreso = await login.Content.ReadFromJsonAsync<IniciarSesionRespuesta>(
            cancellationToken: TestContext.Current.CancellationToken);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ingreso!.Token);

        using var respuesta = await cliente.GetAsync(
            "/api/servicios?nombre=NoExisteEsteServicio",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var servicios = await respuesta.Content
            .ReadFromJsonAsync<List<ServicioRespuesta>>(
                cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(servicios);
        Assert.Empty(servicios);
    }
}
