using Barberia.Api.Seguridad;
using Barberia.Api.Servicios;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace Barberia.Api.Tests;

public class ApiDePrueba : WebApplicationFactory<Program>
{
    private readonly bool _documentacion;

    public ApiDePrueba(bool documentacion = false)
    {
        _documentacion = documentacion;
    }

    public ConfiguracionJwt Jwt { get; } = new()
    {
        Issuer = "Barberia.Pruebas",
        Audience = "Barberia.Clientes.Pruebas",
        ExpirationMinutes = 30,
        SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_documentacion ? "Development" : "Testing");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureAppConfiguration((_, configuracion) =>
            configuracion.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = Jwt.Issuer,
                ["Jwt:Audience"] = Jwt.Audience,
                ["Jwt:ExpirationMinutes"] = Jwt.ExpirationMinutes.ToString(),
                ["Jwt:SigningKey"] = Jwt.SigningKey
            }));

        builder.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IServicioAutenticacion>();
            servicios.RemoveAll<ICatalogoServicios>();
            servicios.AddSingleton<IServicioAutenticacion, AutenticacionDePrueba>();
            servicios.AddSingleton<ICatalogoServicios, CatalogoDePrueba>();
        });
    }

    public HttpClient CrearCliente()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }
}
