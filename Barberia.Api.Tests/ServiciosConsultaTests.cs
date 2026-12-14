using Xunit;
using System.Net;
using System.Net.Http.Json;
using Barberia.Api.Dtos;

namespace Barberia.Api.Tests;

public class ServiciosConsultaTests
{
    [Fact]
    public async Task BuscarNombreInexistenteDevuelveListaVacia()
    {
        using var api = new ApiDePrueba();
        using var cliente = api.CrearCliente();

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