using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args.Length != 3 || !Uri.TryCreate(args[0], UriKind.Absolute, out var baseUrl)
    || !baseUrl.IsLoopback || baseUrl.Scheme != "http"
    || !Regex.IsMatch(args[1], "\\A[a-f0-9]{12}\\z"))
{
    Console.Error.WriteLine("Uso: RegistroHttp http://localhost:PUERTO MARCA_HEX_12 RUTA_RESULTADO_JSON");
    return 2;
}

var prueba = new PruebaRegistro(baseUrl, args[1]);
try
{
    await prueba.Ejecutar();
    await File.WriteAllTextAsync(args[2], JsonSerializer.Serialize(prueba.Resultado(), new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"ComprobacionesHTTP={prueba.Comprobaciones.Count}");
    Console.WriteLine("ResultadoHTTP=Correcto");
    return 0;
}
catch (Exception ex)
{
    await File.WriteAllTextAsync(args[2], JsonSerializer.Serialize(new { Comprobaciones = prueba.Comprobaciones, Error = ex.Message }, new JsonSerializerOptions { WriteIndented = true }));
    Console.Error.WriteLine(ex.Message);
    return 1;
}

sealed class PruebaRegistro(Uri origen, string marca)
{
    public List<string> Comprobaciones { get; } = [];
    private string RutaA => $"/b/http-a-{marca}/registro";
    private string RutaB => $"/b/http-b-{marca}/registro";
    private string EmailA => $"http-a-{marca}@example.test";
    private string EmailB => $"http-b-{marca}@example.test";
    private string EmailSimultaneo => $"http-simultaneo-{marca}@example.test";
    private readonly string clave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));

    public object Resultado() => new
    {
        Marca = marca,
        Comprobaciones,
        AltasEsperadas = new[]
        {
            new { Email = EmailA, BarberiaId = 1 },
            new { Email = EmailB, BarberiaId = 2 },
            new { Email = EmailSimultaneo, BarberiaId = 1 }
        },
        EmailRechazado = $"http-rechazado-{marca}@example.test"
    };

    public async Task Ejecutar()
    {
        using var publicoA = CrearCliente();
        using var publicoB = CrearCliente();
        var formularioA = await Get(publicoA, RutaA);
        var formularioB = await Get(publicoB, RutaB);
        Verificar(formularioA.Codigo == 200 && formularioA.Html.Contains($"HTTP A {marca}")
            && !formularioA.Html.Contains($"HTTP B {marca}"), "El enlace A resuelve su barberia");
        Verificar(formularioB.Codigo == 200 && formularioB.Html.Contains($"HTTP B {marca}")
            && !formularioB.Html.Contains($"HTTP A {marca}"), "El enlace B resuelve su barberia");
        foreach (var ruta in new[] { "/RegistrateForm.aspx", "/RegistrateForm.aspx?BarberiaId=1", "/b/no-existe/registro", $"/b/http-inactiva-{marca}/registro" })
            Verificar((await Get(publicoA, ruta)).Codigo == 404, $"Registro sin destino valido rechazado: {ruta}");

        var invalidos = DatosRegistro(formularioA.Html, $"http-rechazado-{marca}@example.test", "");
        var respuestaInvalida = await Post(publicoA, RutaA, invalidos);
        Verificar(!EsAlta(respuestaInvalida) && respuestaInvalida.Codigo == 200, "Los campos obligatorios se validan en el servidor");

        formularioA = await Get(publicoA, RutaA);
        var respuestaCruzada = await Post(publicoA, RutaB,
            DatosRegistro(formularioA.Html, $"http-rechazado-{marca}@example.test", "Estado cruzado"));
        Verificar(respuestaCruzada.Codigo is 400 or 500 && !EsAlta(respuestaCruzada), "Un formulario de A no se reutiliza en B");

        formularioA = await Get(publicoA, RutaA);
        var datosA = DatosRegistro(formularioA.Html, EmailA, $"Cliente HTTP A {marca}");
        datosA["BarberiaId"] = "2";
        datosA["Perfil"] = "4";
        datosA["ClienteId"] = "999";
        datosA["ctl00$ContentPlaceHolder1$BarberiaId"] = "2";
        var altaA = await Post(publicoA, RutaA + "?BarberiaId=2", datosA);
        Verificar(EsAlta(altaA), "Alta A completada por el formulario real con campos de propietario manipulados");

        formularioB = await Get(publicoB, RutaB);
        var altaB = await Post(publicoB, RutaB, DatosRegistro(formularioB.Html, EmailB, $"Cliente HTTP B {marca}"));
        Verificar(EsAlta(altaB), "Alta B completada por el formulario real");

        foreach (var ruta in new[] { RutaA, RutaB })
        {
            using var duplicado = CrearCliente();
            var formulario = await Get(duplicado, ruta);
            var respuesta = await Post(duplicado, ruta, DatosRegistro(formulario.Html, EmailA, "Duplicado de prueba"));
            Verificar(respuesta.Codigo == 200 && !EsAlta(respuesta)
                && WebUtility.HtmlDecode(respuesta.Html).Contains("No pudimos completar el registro con esos datos.")
                && !respuesta.Html.Contains($"Cliente HTTP A {marca}"), "Correo duplicado con respuesta generica: " + ruta);
        }

        using var simultaneo1 = CrearCliente();
        using var simultaneo2 = CrearCliente();
        var f1 = await Get(simultaneo1, RutaA);
        var f2 = await Get(simultaneo2, RutaA);
        var respuestas = await Task.WhenAll(
            Post(simultaneo1, RutaA, DatosRegistro(f1.Html, EmailSimultaneo, "Alta simultanea")),
            Post(simultaneo2, RutaA, DatosRegistro(f2.Html, EmailSimultaneo, "Alta simultanea")));
        Verificar(respuestas.Count(EsAlta) == 1 && respuestas.All(r => r.Codigo == 200), "Dos envios simultaneos del mismo correo crean una sola cuenta");

        using var sesionA = CrearCliente();
        using var sesionB = CrearCliente();
        await Ingresar(sesionA, EmailA, $"Cliente HTTP A {marca}", $"Cliente HTTP B {marca}");
        await Ingresar(sesionB, EmailB, $"Cliente HTTP B {marca}", $"Cliente HTTP A {marca}");
        var cuentaB = await Get(sesionB, "/MiCuenta.aspx?BarberiaId=1&clienteId=1");
        Verificar(cuentaB.Codigo == 200 && cuentaB.Html.Contains($"Cliente HTTP B {marca}")
            && !cuentaB.Html.Contains($"Cliente HTTP A {marca}"), "Modificar la URL de Mi cuenta no cambia la identidad autenticada");

        Verificar((await Get(sesionA, "/NuevoCliente.aspx")).Codigo == 403, "Un Cliente no accede al alta de Recepcion");
        Verificar((await Get(sesionA, "/AgendaRecepcion.aspx")).Codigo == 403, "Un Cliente no accede a la agenda de Recepcion");
        Verificar((await Get(sesionA, RutaB)).Codigo == 403, "La sesion autenticada no utiliza el registro publico de otro local");

        using var fallido = CrearCliente();
        var ingreso = await Get(fallido, "/Ingresar.aspx");
        var camposIngreso = CamposOcultos(ingreso.Html);
        camposIngreso[Campo("txtEmail")] = EmailA;
        camposIngreso[Campo("txtPassword")] = clave + "incorrecta";
        camposIngreso[Campo("btnIngresar")] = "Ingresar";
        var respuestaIngreso = await Post(fallido, "/Ingresar.aspx", camposIngreso);
        var cuentaNoAutorizada = await Get(fallido, "/MiCuenta.aspx");
        Verificar(respuestaIngreso.Ruta.EndsWith("/Ingresar.aspx", StringComparison.OrdinalIgnoreCase)
            && cuentaNoAutorizada.Ruta.EndsWith("/Ingresar.aspx", StringComparison.OrdinalIgnoreCase), "Una contrasena incorrecta no crea una sesion de cliente");
    }

    private async Task Ingresar(HttpClient cliente, string email, string nombrePropio, string nombreAjeno)
    {
        var formulario = await Get(cliente, "/Ingresar.aspx");
        var datos = CamposOcultos(formulario.Html);
        datos[Campo("txtEmail")] = email;
        datos[Campo("txtPassword")] = clave;
        datos[Campo("btnIngresar")] = "Ingresar";
        var respuesta = await Post(cliente, "/Ingresar.aspx", datos);
        Verificar(respuesta.Codigo == 200 && respuesta.Ruta.EndsWith("/MiCuenta.aspx", StringComparison.OrdinalIgnoreCase)
            && respuesta.Html.Contains(nombrePropio) && !respuesta.Html.Contains(nombreAjeno), "El cliente ingresa y ve su propia ficha: " + email);
    }

    private HttpClient CrearCliente() => new(new HttpClientHandler
    {
        CookieContainer = new CookieContainer(), AllowAutoRedirect = true, MaxAutomaticRedirections = 8
    }) { BaseAddress = origen, Timeout = TimeSpan.FromSeconds(45) };

    private Dictionary<string, string> DatosRegistro(string html, string email, string nombre)
    {
        var datos = CamposOcultos(html);
        datos[Campo("txtNombre")] = nombre;
        datos[Campo("txtApellido")] = "Prueba aislada";
        datos[Campo("txtTelefono")] = "1111222233";
        datos[Campo("txtEmail")] = email;
        datos[Campo("txtPassword")] = clave;
        datos[Campo("btnRegistrar")] = "Crear cuenta";
        return datos;
    }

    private static Dictionary<string, string> CamposOcultos(string html)
    {
        var datos = new Dictionary<string, string>();
        foreach (Match entrada in Regex.Matches(html, "<input\\b[^>]*>", RegexOptions.IgnoreCase))
        {
            var atributos = Regex.Matches(entrada.Value, "(?<nombre>[\\w:-]+)\\s*=\\s*[\\\"'](?<valor>[^\\\"']*)[\\\"']")
                .ToDictionary(m => m.Groups["nombre"].Value, m => WebUtility.HtmlDecode(m.Groups["valor"].Value), StringComparer.OrdinalIgnoreCase);
            if (atributos.TryGetValue("type", out var tipo) && tipo.Equals("hidden", StringComparison.OrdinalIgnoreCase)
                && atributos.TryGetValue("name", out var nombre))
                datos[nombre] = atributos.GetValueOrDefault("value", "");
        }
        if (!datos.ContainsKey("__VIEWSTATE"))
            throw new InvalidOperationException("La respuesta no contiene un formulario WebForms valido.");
        return datos;
    }

    private static string Campo(string nombre) => "ctl00$ContentPlaceHolder1$" + nombre;
    private static bool EsAlta(Pagina pagina) => pagina.Codigo == 200
        && pagina.Ruta.EndsWith("/RegistroExitoso.aspx", StringComparison.OrdinalIgnoreCase);
    private static async Task<Pagina> Get(HttpClient cliente, string ruta)
    {
        using var respuesta = await cliente.GetAsync(ruta);
        return new((int)respuesta.StatusCode, respuesta.RequestMessage!.RequestUri!.AbsolutePath, await respuesta.Content.ReadAsStringAsync());
    }
    private static async Task<Pagina> Post(HttpClient cliente, string ruta, Dictionary<string, string> datos)
    {
        using var cuerpo = new FormUrlEncodedContent(datos);
        using var respuesta = await cliente.PostAsync(ruta, cuerpo);
        return new((int)respuesta.StatusCode, respuesta.RequestMessage!.RequestUri!.AbsolutePath, await respuesta.Content.ReadAsStringAsync());
    }
    private void Verificar(bool condicion, string nombre)
    {
        if (!condicion) throw new InvalidOperationException("Fallo HTTP: " + nombre);
        Comprobaciones.Add(nombre);
        Console.WriteLine("OK: " + nombre);
    }
    private sealed record Pagina(int Codigo, string Ruta, string Html);
}
