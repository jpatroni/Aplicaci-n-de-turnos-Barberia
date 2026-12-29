using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Barberia.Api.Dtos;
using Barberia.Api.Servicios;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Barberia.Api.Tests;

[Collection("SqlLocal")]
public class AislamientoSqlTests
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    // Opt-in: crea una base local descartable. No crea cuentas en SQL ni toca BarberiaDB.
    [Fact(Explicit = true)]
    public async Task CatalogoSqlRealAislaLecturasAltasCambiosYBajas()
    {
        await using var datos = await BaseSqlDePrueba.Crear();
        using var api = new ApiSqlDePrueba(datos.Conexion);
        using var localA = api.CrearCliente();
        using var localB = api.CrearCliente();
        await AislamientoBarberiasTests.Ingresar(localA, "admin@example.com");
        await AislamientoBarberiasTests.Ingresar(localB, "admin-b@example.com");

        var listaA = await localA.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios", Cancelacion);
        Assert.Equal(1, Assert.Single(listaA!).Id);
        var listaB = await localB.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios", Cancelacion);
        Assert.Equal(new[] { 2, 3 }, listaB!.Select(s => s.Id).Order());
        Assert.Equal(1, Assert.Single((await localA.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios?nombre=Compartido", Cancelacion))!).Id);
        Assert.Equal(2, Assert.Single((await localB.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios?nombre=Compartido", Cancelacion))!).Id);
        Assert.Empty((await localA.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios?nombre=Solo", Cancelacion))!);

        foreach (var (cliente, ajeno) in new[] { (localA, 2), (localB, 1) })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/servicios/{ajeno}", Cancelacion)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await cliente.PutAsJsonAsync($"/api/servicios/{ajeno}",
                new { nombre = "Cambio ajeno", precio = 999, duracionMinutos = 60 }, Cancelacion)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await cliente.DeleteAsync($"/api/servicios/{ajeno}", Cancelacion)).StatusCode);
        }
        Assert.Equal(2, await datos.Escalar<int>("SELECT COUNT(*) FROM dbo.Servicios WHERE Id IN (1,2) AND Nombre=N'Compartido' AND Activo=1;"));
        Assert.Equal(HttpStatusCode.NotFound, (await localA.GetAsync("/api/servicios/4", Cancelacion)).StatusCode);

        localA.DefaultRequestHeaders.Add("X-Barberia-Id", "2");
        using var alta = await localA.PostAsJsonAsync("/api/servicios?barberiaId=2",
            new { nombre = "Alta local A", precio = 12345.67m, duracionMinutos = 30, barberiaId = 2 }, Cancelacion);
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var creado = await alta.Content.ReadFromJsonAsync<CrearServicioRespuesta>(cancellationToken: Cancelacion);
        Assert.NotNull(creado);
        Assert.Equal(1, await datos.Escalar<int>($"SELECT BarberiaId FROM dbo.Servicios WHERE Id={creado.Id};"));
        Assert.Equal(12345.67m, await datos.Escalar<decimal>($"SELECT Precio FROM dbo.Servicios WHERE Id={creado.Id};"));
        Assert.Equal(HttpStatusCode.NotFound, (await localB.GetAsync($"/api/servicios/{creado.Id}", Cancelacion)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await localA.PutAsJsonAsync($"/api/servicios/{creado.Id}",
            new { nombre = "Propio actualizado", precio = 15000, duracionMinutos = 60 }, Cancelacion)).StatusCode);
        Assert.Equal("Propio actualizado", await datos.Escalar<string>($"SELECT Nombre FROM dbo.Servicios WHERE Id={creado.Id};"));
        Assert.Equal(HttpStatusCode.NoContent, (await localA.DeleteAsync($"/api/servicios/{creado.Id}", Cancelacion)).StatusCode);
        Assert.False(await datos.Escalar<bool>($"SELECT Activo FROM dbo.Servicios WHERE Id={creado.Id};"));
        Assert.Equal(HttpStatusCode.NotFound, (await localA.GetAsync($"/api/servicios/{creado.Id}", Cancelacion)).StatusCode);
        Assert.Equal(0, await datos.Escalar<int>("SELECT COUNT(*) FROM dbo.Servicios WHERE BarberiaId IS NULL;"));

        // El SQL tambien debe rechazar un local desactivado despues de autorizar la peticion.
        await datos.Ejecutar("UPDATE dbo.Barberias SET Activo=0 WHERE Id=1;");
        Assert.Empty((await localA.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios", Cancelacion))!);
        Assert.Equal(HttpStatusCode.NotFound, (await localA.GetAsync("/api/servicios/1", Cancelacion)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await localA.PostAsJsonAsync("/api/servicios",
            new { nombre = "No se debe crear", precio = 10000, duracionMinutos = 30 }, Cancelacion)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await localA.PutAsJsonAsync("/api/servicios/1",
            new { nombre = "No se debe cambiar", precio = 10000, duracionMinutos = 30 }, Cancelacion)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await localA.DeleteAsync("/api/servicios/1", Cancelacion)).StatusCode);
        Assert.Equal(2, (await localB.GetFromJsonAsync<List<ServicioRespuesta>>("/api/servicios", Cancelacion))!.Count);
        Assert.Equal(0, await datos.Escalar<int>("SELECT COUNT(*) FROM dbo.Servicios WHERE Nombre LIKE N'No se debe%';"));
    }

    private sealed class ApiSqlDePrueba(string conexion) : ApiDePrueba
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureAppConfiguration((_, configuracion) => configuracion.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:BarberiaDB"] = conexion }));
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<ICatalogoServicios>();
                servicios.AddScoped<ICatalogoServicios, CatalogoServicios>();
            });
        }
    }

    internal sealed class BaseSqlDePrueba : IAsyncDisposable
    {
        private readonly string _nombre = "BarberUP_Api_Test_" + Guid.NewGuid().ToString("N")[..12];
        private readonly string _master;
        private bool _creada;
        public string Conexion { get; }

        private BaseSqlDePrueba(string servidor)
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = servidor, InitialCatalog = "master", IntegratedSecurity = true,
                Encrypt = SqlConnectionEncryptOption.Mandatory, TrustServerCertificate = true, ConnectTimeout = 5
            };
            _master = builder.ConnectionString;
            builder.InitialCatalog = _nombre;
            Conexion = builder.ConnectionString;
        }

        public static async Task<BaseSqlDePrueba> Crear()
        {
            string? servidor = Environment.GetEnvironmentVariable("BARBERUP_SQL_TEST_SERVER");
            if (servidor is not (".\\SQLEXPRESS" or "localhost\\SQLEXPRESS" or "." or "localhost"))
                throw new InvalidOperationException("Configura BARBERUP_SQL_TEST_SERVER con una instancia SQL Server local para ejecutar esta prueba explicita.");
            var datos = new BaseSqlDePrueba(servidor);
            datos.VerificarNombre();
            try
            {
                using var master = new SqlConnection(datos._master);
                await master.OpenAsync(Cancelacion);
                using var crear = new SqlCommand($"CREATE DATABASE [{datos._nombre}];", master) { CommandTimeout = 60 };
                await crear.ExecuteNonQueryAsync(Cancelacion);
                datos._creada = true;
                await datos.Ejecutar("""
                    CREATE TABLE dbo.Barberias(Id INT PRIMARY KEY,Nombre NVARCHAR(100) NOT NULL,Activo BIT NOT NULL);
                    CREATE TABLE dbo.Servicios(
                        Id INT IDENTITY PRIMARY KEY, BarberiaId INT NULL REFERENCES dbo.Barberias(Id),
                        Nombre NVARCHAR(100) NOT NULL, Precio DECIMAL(10,2) NOT NULL,
                        DuracionMinutos INT NOT NULL, Activo BIT NOT NULL);
                    INSERT dbo.Barberias VALUES(1,N'Local A',1),(2,N'Local B',1);
                    INSERT dbo.Servicios(BarberiaId,Nombre,Precio,DuracionMinutos,Activo) VALUES
                        (1,N'Compartido',10000,30,1),(2,N'Compartido',15000,30,1),
                        (2,N'Solo B',20000,60,1),(1,N'Oculto A',10000,30,0);
                    """);
                return datos;
            }
            catch { await datos.DisposeAsync(); throw; }
        }

        public async Task Ejecutar(string sql)
        {
            using var conexion = new SqlConnection(Conexion);
            await conexion.OpenAsync(Cancelacion);
            using var comando = new SqlCommand(sql, conexion) { CommandTimeout = 10 };
            await comando.ExecuteNonQueryAsync(Cancelacion);
        }

        public async Task<T> Escalar<T>(string sql)
        {
            using var conexion = new SqlConnection(Conexion);
            await conexion.OpenAsync(Cancelacion);
            using var comando = new SqlCommand(sql, conexion) { CommandTimeout = 10 };
            return (T)(await comando.ExecuteScalarAsync(Cancelacion))!;
        }

        private void VerificarNombre()
        {
            if (!Regex.IsMatch(_nombre, "\\ABarberUP_Api_Test_[a-f0-9]{12}\\z"))
                throw new InvalidOperationException("El nombre no corresponde a una base descartable de esta prueba.");
        }

        public async ValueTask DisposeAsync()
        {
            if (!_creada) return;
            VerificarNombre();
            SqlConnection.ClearAllPools();
            using var master = new SqlConnection(_master);
            await master.OpenAsync();
            using var borrar = new SqlCommand(
                $"ALTER DATABASE [{_nombre}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_nombre}];", master)
                { CommandTimeout = 15 };
            await borrar.ExecuteNonQueryAsync();
            _creada = false;
        }
    }
}
