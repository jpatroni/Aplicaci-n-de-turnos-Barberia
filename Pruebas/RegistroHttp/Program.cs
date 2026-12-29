using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args.Length is not (3 or 4) || !Uri.TryCreate(args[0], UriKind.Absolute, out var baseUrl)
    || !baseUrl.IsLoopback || baseUrl.Scheme != "http"
    || !Regex.IsMatch(args[1], "\\A[a-f0-9]{12}\\z"))
{
    Console.Error.WriteLine("Uso: RegistroHttp http://localhost:PUERTO MARCA_HEX_12 RUTA_RESULTADO_JSON [URL_API_LOCAL]");
    return 2;
}

var prueba = new PruebaRegistro(baseUrl, args[1]);
Uri? apiUrl = null;
if (args.Length == 4 && (!Uri.TryCreate(args[3], UriKind.Absolute, out apiUrl) || !apiUrl.IsLoopback || apiUrl.Scheme != "http"))
    return 2;
try
{
    await prueba.Ejecutar();
    if (apiUrl != null)
        await prueba.VerificarApi(apiUrl);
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
    private bool apiVerificada;

    public object Resultado() => new
    {
        Marca = marca,
        ApiVerificada = apiVerificada,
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
        await VerificarCatalogosPublicos(publicoA);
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
        await VerificarNavegacionPrivada(sesionA, sesionB);
        await VerificarReservas(sesionA, sesionB);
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

    private async Task VerificarCatalogosPublicos(HttpClient cliente)
    {
        foreach (var (local, ajeno) in new[] { ("a", "b"), ("b", "a") })
        {
            string inicio = $"/b/http-{local}-{marca}";
            foreach (var sufijo in new[] { "", "/servicios" })
            {
                var pagina = await Get(cliente, inicio + sufijo);
                Verificar(pagina.Codigo == 200
                    && pagina.Html.Contains($"API {local.ToUpperInvariant()} {marca}")
                    && !pagina.Html.Contains($"API {ajeno.ToUpperInvariant()} {marca}")
                    && !pagina.Html.Contains($"Oculto {marca}"),
                    "Catalogo publico exclusivo y activo: " + inicio + sufijo);
                if (sufijo.Length == 0)
                    Verificar(pagina.Html.Contains($"Barbero {local.ToUpperInvariant()} {marca}")
                        && !pagina.Html.Contains($"Barbero {ajeno.ToUpperInvariant()} {marca}")
                        && pagina.Html.Contains(inicio + "/servicios")
                        && pagina.Html.Contains(inicio + "/registro"),
                        "Inicio muestra su equipo y conserva el local en la navegacion: " + local);
            }
        }
        foreach (var ruta in new[] { "/Default.aspx", "/Servicios.aspx" })
        {
            using var sinEnlace = CrearCliente();
            var pagina = await Get(sinEnlace, ruta);
            Verificar(pagina.Ruta.EndsWith("/Ingresar.aspx", StringComparison.OrdinalIgnoreCase)
                && !pagina.Html.Contains($"API A {marca}") && !pagina.Html.Contains($"API B {marca}"),
                "Una visita sin enlace ni cuenta no elige un local por defecto: " + ruta);
        }
        foreach (var (local, ajeno) in new[] { ("a", "b"), ("b", "a") })
        {
            using var visita = CrearCliente();
            string inicio = $"/b/http-{local}-{marca}";
            await Get(visita, inicio);
            foreach (var (ruta, destino) in new[] { ("/", inicio), ("/Servicios.aspx", inicio + "/servicios") })
            {
                var pagina = await Get(visita, ruta);
                Verificar(pagina.Codigo == 200 && pagina.Ruta == destino
                    && !pagina.Html.Contains($"API {ajeno.ToUpperInvariant()} {marca}"),
                    "Sin enlace, vuelve al ultimo local visitado: " + local + ruta);
            }
            Verificar((await Get(visita, "/MiCuenta.aspx")).Ruta.EndsWith("/Ingresar.aspx", StringComparison.OrdinalIgnoreCase),
                "El ultimo local visitado no reemplaza el ingreso a una cuenta: " + local);
        }
        foreach (var slug in new[] { "no-existe", $"http-inactiva-{marca}", "../TotalManager.aspx" })
        {
            using var alterado = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = origen };
            alterado.DefaultRequestHeaders.Add("Cookie", "BarberUP.UltimoEnlace=" + slug);
            Verificar((await Get(alterado, "/")).Ruta.EndsWith("/Ingresar.aspx", StringComparison.OrdinalIgnoreCase),
                "Un ultimo local alterado o pausado no se utiliza: " + slug);
        }
        foreach (var local in new[] { "no-existe", $"http-inactiva-{marca}" })
            foreach (var sufijo in new[] { "", "/servicios", "/ingresar" })
                Verificar((await Get(cliente, "/b/" + local + sufijo)).Codigo == 404,
                    "Enlace de catalogo desconocido o inactivo rechazado: " + local + sufijo);

        var formulario = await Get(cliente, $"/b/http-a-{marca}/servicios");
        var cruzado = await Post(cliente, $"/b/http-b-{marca}/servicios", CamposOcultos(formulario.Html));
        Verificar(cruzado.Codigo is 400 or 500, "El estado del catalogo A no se acepta en el catalogo B");
    }

    private async Task VerificarNavegacionPrivada(HttpClient sesionA, HttpClient sesionB)
    {
        foreach (var (cliente, local, ajeno) in new[] { (sesionA, "a", "b"), (sesionB, "b", "a") })
        {
            string inicio = $"/b/http-{local}-{marca}";
            foreach (var sufijo in new[] { "", "/servicios", "/mi-cuenta", "/reservar" })
            {
                var pagina = await Get(cliente, inicio + sufijo + "?BarberiaId=" + (local == "a" ? 2 : 1));
                Verificar(pagina.Codigo == 200 && pagina.Html.Contains($"API {local.ToUpperInvariant()} {marca}")
                    && !pagina.Html.Contains($"API {ajeno.ToUpperInvariant()} {marca}"),
                    "La cuenta conserva su catalogo pese a parametros manipulados: " + local + sufijo);
                Verificar((await Get(cliente, $"/b/http-{ajeno}-{marca}" + sufijo)).Codigo == 403,
                    "Una cuenta no utiliza las pantallas de otro local: " + local + sufijo);
            }
        }
        foreach (var ruta in new[] { "/Recepcion.aspx", "/Administracion.aspx", "/GestionServicios.aspx", "/GestionBarberos.aspx" })
            Verificar((await Get(sesionA, ruta)).Codigo == 403, "El perfil Cliente no accede al personal: " + ruta);

        using var otroIngreso = CrearCliente();
        string rutaB = $"/b/http-b-{marca}/ingresar";
        var formulario = await Get(otroIngreso, rutaB);
        var datos = CamposOcultos(formulario.Html);
        datos[Campo("txtEmail")] = EmailA;
        datos[Campo("txtPassword")] = clave;
        datos[Campo("btnIngresar")] = "Ingresar";
        var respuesta = await Post(otroIngreso, rutaB, datos);
        Verificar(respuesta.Codigo == 200 && respuesta.Ruta == rutaB
            && WebUtility.HtmlDecode(respuesta.Html).Contains("El correo o la contraseña no son correctos.")
            && (await Get(otroIngreso, $"/b/http-b-{marca}/mi-cuenta")).Ruta == rutaB,
            "El ingreso de B no autentica credenciales pertenecientes a A");
    }

    private async Task VerificarReservas(HttpClient sesionA, HttpClient sesionB)
    {
        DateTime fecha = DateTime.Today.AddDays(7);
        while (fecha.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Monday) fecha = fecha.AddDays(1);
        foreach (var (cliente, local, id) in new[] { (sesionA, "a", "1"), (sesionB, "b", "2") })
        {
            string inicio = $"/b/http-{local}-{marca}";
            var formulario = await Get(cliente, inicio + "/reservar");
            var campos = CamposOcultos(formulario.Html);
            campos[Campo("ddlServicio")] = id;
            campos[Campo("ddlBarbero")] = id;
            campos[Campo("txtFecha")] = fecha.ToString("yyyy-MM-dd");
            campos[Campo("btnConsultarHorarios")] = "Consultar horarios";
            var disponibilidad = await Post(cliente, inicio + "/reservar", campos);
            string horario = Regex.Match(disponibilidad.Html,
                "<select[^>]*name=\"" + Regex.Escape(Campo("ddlHorario"))
                + "\"[^>]*>.*?<option[^>]*value=\"(?<hora>[0-9]{2}:[0-9]{2})\"",
                RegexOptions.Singleline).Groups["hora"].Value;
            Verificar(disponibilidad.Codigo == 200 && horario.Length == 5,
                "Disponibilidad real del barbero del local " + local);
            campos = CamposOcultos(disponibilidad.Html);
            campos[Campo("ddlServicio")] = id;
            campos[Campo("ddlBarbero")] = id;
            campos[Campo("txtFecha")] = fecha.ToString("yyyy-MM-dd");
            campos[Campo("ddlHorario")] = horario;
            campos[Campo("btnConfirmarTurno")] = "Confirmar turno";
            var confirmacion = await Post(cliente, inicio + "/reservar?BarberiaId=999999&clienteId=999999", campos);
            Verificar(confirmacion.Codigo == 200 && confirmacion.Ruta == inicio + "/mi-cuenta"
                && WebUtility.HtmlDecode(confirmacion.Html).Contains("¡Turno confirmado")
                && confirmacion.Html.Contains($"Barbero {local.ToUpperInvariant()} {marca}")
                && !confirmacion.Html.Contains($"Barbero {(local == "a" ? "B" : "A")} {marca}"),
                "La reserva usa la ficha autenticada y aparece solo en su cuenta: " + local
                + " (HTTP " + confirmacion.Codigo + ", ruta " + confirmacion.Ruta + ", mensaje "
                + WebUtility.HtmlDecode(Regex.Match(confirmacion.Html, "<span[^>]*id=\"[^\"]*lblMensaje\"[^>]*>(?<texto>.*?)</span>", RegexOptions.Singleline).Groups["texto"].Value) + ")");
        }
        var ajeno = await Get(sesionA, $"/b/http-a-{marca}/reservar?idBarbero=2");
        Verificar(ajeno.Codigo == 200 && !ajeno.Html.Contains($"Barbero B {marca}"),
            "Un ID ajeno no incorpora un barbero al formulario de reserva");

        using var visitante = CrearCliente();
        string rutaServicios = $"/b/http-a-{marca}/servicios";
        var catalogo = await Get(visitante, rutaServicios);
        var seleccion = CamposOcultos(catalogo.Html);
        seleccion[Campo("rptServicios$ctl00$btnElegirServicio")] = "Elegir servicio";
        var ingreso = await Post(visitante, rutaServicios, seleccion);
        string rutaIngreso = $"/b/http-a-{marca}/ingresar";
        Verificar(ingreso.Ruta == rutaIngreso, "Elegir un servicio publico lleva al ingreso del mismo local");
        var datosIngreso = CamposOcultos(ingreso.Html);
        datosIngreso[Campo("txtEmail")] = EmailA;
        datosIngreso[Campo("txtPassword")] = clave;
        datosIngreso[Campo("btnIngresar")] = "Ingresar";
        var reserva = await Post(visitante, rutaIngreso, datosIngreso);
        Verificar(reserva.Codigo == 200 && reserva.Ruta == $"/b/http-a-{marca}/reservar"
            && Regex.IsMatch(reserva.Html, "<option[^>]*selected=\"selected\"[^>]*value=\"1\""),
            "El ingreso conserva la eleccion de servicio de su propio local");
    }

    public async Task VerificarApi(Uri apiUrl)
    {
        using var clienteA = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { BaseAddress = apiUrl, Timeout = TimeSpan.FromSeconds(45) };
        using var clienteB = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { BaseAddress = apiUrl, Timeout = TimeSpan.FromSeconds(45) };
        Verificar((await Get(clienteA, "/api/servicios")).Codigo == 401, "API: el catalogo no se consulta sin token");
        foreach (var (cliente, email, local) in new[] { (clienteA, EmailA, 1), (clienteB, EmailB, 2) })
        {
            using var respuesta = await cliente.PostAsJsonAsync("/api/autenticacion/login",
                new { email, contrasena = clave, barberiaId = local == 1 ? 2 : 1, perfil = 2 });
            string texto = await respuesta.Content.ReadAsStringAsync();
            using var ingreso = JsonDocument.Parse(texto);
            Verificar(respuesta.StatusCode == HttpStatusCode.OK
                && ingreso.RootElement.GetProperty("barberiaId").GetInt32() == local
                && ingreso.RootElement.GetProperty("perfil").GetInt32() == 1
                && !ingreso.RootElement.TryGetProperty("passwordHash", out _),
                "API: el login obtiene perfil y barberia de SQL para el local " + local);
            cliente.DefaultRequestHeaders.Authorization = new("Bearer", ingreso.RootElement.GetProperty("token").GetString());
            cliente.DefaultRequestHeaders.Add("X-Barberia-Id", local == 1 ? "2" : "1");
            var catalogo = await Get(cliente, "/api/servicios?barberiaId=" + (local == 1 ? 2 : 1));
            using var listado = JsonDocument.Parse(catalogo.Html);
            Verificar(catalogo.Codigo == 200 && listado.RootElement.GetArrayLength() == 1
                && listado.RootElement[0].GetProperty("nombre").GetString() == $"API {(local == 1 ? "A" : "B")} {marca}",
                "API: SQL devuelve exclusivamente el catalogo del local " + local);
            Verificar((await Get(cliente, "/api/servicios/" + (local == 1 ? 2 : 1))).Codigo == 404,
                "API: el ID de servicio ajeno responde 404 para el local " + local);
            using var cambio = await cliente.PostAsJsonAsync("/api/servicios",
                new { nombre = "Cliente no autorizado", precio = 10000, duracionMinutos = 30 });
            Verificar(cambio.StatusCode == HttpStatusCode.Forbidden,
                "API: la cuenta Cliente no modifica el catalogo del local " + local);
        }
        apiVerificada = true;
    }

    private async Task Ingresar(HttpClient cliente, string email, string nombrePropio, string nombreAjeno)
    {
        var formulario = await Get(cliente, "/Ingresar.aspx");
        var datos = CamposOcultos(formulario.Html);
        datos[Campo("txtEmail")] = email;
        datos[Campo("txtPassword")] = clave;
        datos[Campo("btnIngresar")] = "Ingresar";
        var respuesta = await Post(cliente, "/Ingresar.aspx", datos);
        Verificar(respuesta.Codigo == 200 && (respuesta.Ruta.EndsWith("/MiCuenta.aspx", StringComparison.OrdinalIgnoreCase)
                || respuesta.Ruta.EndsWith("/mi-cuenta", StringComparison.OrdinalIgnoreCase))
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
        && (pagina.Ruta.EndsWith("/RegistroExitoso.aspx", StringComparison.OrdinalIgnoreCase)
            || pagina.Ruta.EndsWith("/registro-exitoso", StringComparison.OrdinalIgnoreCase));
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
