using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using Barberia.Api.Modelos;
using Barberia.Api.Servicios;
using BarberUP.Seguridad;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Barberia.Api.Tests;

[Collection("SqlLocal")]
public class LimiteIngresoTests
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("admin@example.com")]
    [InlineData("ausente@example.test")]
    public async Task LimiteDevuelve429SinConsultarLaCuentaNiRevelarSiExiste(string correo)
    {
        using var api = new ApiConLimite();
        using var cliente = api.CrearCliente();
        cliente.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.18");
        cliente.DefaultRequestHeaders.Add("X-Barberia-Id", "2");
        var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new { email = correo, contrasena = "Ficticia" }, Cancelacion);
        Assert.Equal(HttpStatusCode.TooManyRequests, respuesta.StatusCode);
        Assert.Equal("120", respuesta.Headers.RetryAfter?.ToString());
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: Cancelacion);
        Assert.StartsWith("Se alcanzó el límite de intentos.", problema?.Title);
        Assert.DoesNotContain(correo, await respuesta.Content.ReadAsStringAsync(Cancelacion));
        Assert.Equal(correo, api.Control.Correo);
        Assert.NotEqual("203.0.113.18", api.Control.Origen);
        Assert.Equal(0, api.Autenticacion.Llamadas);
    }

    [Fact]
    public async Task FalloDelControlNoPermiteAutenticar()
    {
        using var api = new ApiConLimite();
        api.Control.Falla = true;
        using var cliente = api.CrearCliente();
        var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new { email = "admin@example.com", contrasena = "Ficticia" }, Cancelacion);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, respuesta.StatusCode);
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
        Assert.DoesNotContain("ERROR_SQL_FICTICIO", await respuesta.Content.ReadAsStringAsync(Cancelacion));
        Assert.Equal(0, api.Autenticacion.Llamadas);
    }

    [Fact]
    public async Task CorreoDemasiadoLargoNoLlegaALaBase()
    {
        using var api = new ApiConLimite();
        using var cliente = api.CrearCliente();
        var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
            new { email = new string('a', 250)+"@example.test", contrasena = "Ficticia" }, Cancelacion);
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Null(api.Control.Correo);
        Assert.Equal(0, api.Autenticacion.Llamadas);
    }

    [Fact(Explicit = true)]
    public async Task ControlSqlRealPersisteAlRecrearElServidorApi()
    {
        await using var datos = await AislamientoSqlTests.BaseSqlDePrueba.Crear();
        await datos.Ejecutar("CREATE TABLE dbo.Usuarios(Id INT PRIMARY KEY);");
        var nombre = new SqlConnectionStringBuilder(datos.Conexion).InitialCatalog;
        var ruta = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../BaseDeDatos/15_Local_ControlIntentosIngreso.sql"));
        var migracion = File.ReadAllText(ruta).Replace("N'BarberiaDB'", "N'"+nombre+"'");
        await datos.Ejecutar(migracion);
        using (var api = new ApiConControlSql(datos.Conexion))
        using (var cliente = api.CrearCliente())
        {
            for (var n=0;n<10;n++)
            {
                var r = await cliente.PostAsJsonAsync("/api/autenticacion/login",
                    new { email="admin@example.com", contrasena="Incorrecta" }, Cancelacion);
                Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
                r.Dispose();
            }
        }
        await datos.Ejecutar(migracion);
        using var reiniciada = new ApiConControlSql(datos.Conexion);
        using var otraSesion = reiniciada.CrearCliente();
        otraSesion.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.19");
        var bloqueado = await otraSesion.PostAsJsonAsync("/api/autenticacion/login",
            new { email="ADMIN@EXAMPLE.COM", contrasena="ClaveDePrueba" }, Cancelacion);
        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueado.StatusCode);
        Assert.NotNull(bloqueado.Headers.RetryAfter);
        Assert.Equal(10, await datos.Escalar<int>("SELECT Intentos FROM dbo.ControlIntentosIngreso WHERE Tipo=1;"));
    }

    private sealed class ApiConControlSql(string conexion) : ApiDePrueba
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<IControlIntentosIngreso>();
                servicios.AddSingleton<IControlIntentosIngreso>(new ControlIntentosIngresoSql(()=>new SqlConnection(conexion)));
            });
        }
    }

    private sealed class ApiConLimite : ApiDePrueba
    {
        public ControlFicticio Control { get; } = new();
        public AutenticacionFicticia Autenticacion { get; } = new();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<IControlIntentosIngreso>();
                servicios.RemoveAll<IServicioAutenticacion>();
                servicios.AddSingleton<IControlIntentosIngreso>(Control);
                servicios.AddSingleton<IServicioAutenticacion>(Autenticacion);
            });
        }
    }

    private sealed class ControlFicticio : IControlIntentosIngreso
    {
        public string? Correo { get; private set; }
        public string? Origen { get; private set; }
        public bool Falla { get; set; }
        public ResultadoControlIngreso Reservar(string email, string origen)
        {
            Correo = email;
            Origen = origen;
            if (Falla) throw new FalloSqlFicticio();
            return new(false, 120);
        }
    }
    private sealed class FalloSqlFicticio : DbException
    { public FalloSqlFicticio() : base("ERROR_SQL_FICTICIO") { } }

    private sealed class AutenticacionFicticia : IServicioAutenticacion
    {
        public int Llamadas { get; private set; }
        public UsuarioAutenticacion? Autenticar(string email, string contrasena)
        { Llamadas++; throw new InvalidOperationException("No debía consultar credenciales."); }
    }
}
