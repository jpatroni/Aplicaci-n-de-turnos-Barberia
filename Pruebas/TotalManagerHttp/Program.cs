using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Datos;
using Dominio;
using Aplicación_de_turnos_Barberia.Seguridad;

internal static partial class Program
{
    private static readonly string marca = Guid.NewGuid().ToString("N").Substring(0, 12);
    private static readonly string nombreDb = "BarberUP_TM_Test_" + marca;
    private static readonly List<string> pruebas = new List<string>();
    private static readonly List<string> archivos = new List<string>();
    private static readonly string origen = "http://localhost:53621";
    private static string repositorio, cadena, clave, hash, emailManager, adminA, recepcionA, adminB;
    private static int managerId, localA, localB;
    private static bool completo;
    private static Process iis;
    private const string Prefijo = "ctl00$ContentPlaceHolder1$";

    private static int Main()
    {
        repositorio = Directory.GetCurrentDirectory();
        string anterior = Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        bool creada = false;
        try
        {
            if (!File.Exists(Path.Combine(repositorio, "Web", "Web.csproj"))) throw new InvalidOperationException("Ejecutar desde la raíz del repositorio.");
            if (!Regex.IsMatch(nombreDb, @"\ABarberUP_TM_Test_[a-f0-9]{12}\z")) throw new InvalidOperationException("Base inválida.");
            using (var aleatorio = RandomNumberGenerator.Create()) { var bytes = new byte[24]; aleatorio.GetBytes(bytes); clave = Convert.ToBase64String(bytes); }
            hash = Contrasenas.GenerarHash(clave);
            emailManager = "manager-" + marca + "@example.test";
            adminA = "admin-a-" + marca + "@example.test";
            recepcionA = "recepcion-a-" + marca + "@example.test";
            adminB = "admin-b-" + marca + "@example.test";
            using (var master = new SqlConnection(Maestra())) { master.Open(); Ejecutar(master, "CREATE DATABASE [" + nombreDb + "];"); creada = true; }
            cadena = new SqlConnectionStringBuilder(Maestra()) { InitialCatalog = nombreDb }.ConnectionString;
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", cadena);
            Preparar();
            ProbarInicializacion();
            IniciarServidor();
            ProbarHttp().GetAwaiter().GetResult();
            ProbarTransaccionYPermisos();
            ProbarConfiguracionLocales().GetAwaiter().GetResult();
            ProbarAsistencia().GetAwaiter().GetResult();
            ProbarRevocacion().GetAwaiter().GetResult();
            ProbarEntradaGeneral().GetAwaiter().GetResult();
            completo = true;
            Console.WriteLine("Comprobaciones=" + pruebas.Count);
            Console.WriteLine("Resultado=Correcto");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message); return 1; }
        finally
        {
            if (iis != null)
            {
                if (!iis.HasExited) { iis.StandardInput.WriteLine("q"); if (!iis.WaitForExit(5000)) { iis.Kill(); iis.WaitForExit(); } }
                iis.Dispose();
            }
            foreach (string archivo in archivos)
            {
                string destino = Path.GetFullPath(archivo);
                string raiz = Path.GetFullPath(Path.Combine(repositorio, "Web", "Imagenes", "Barberos")) + Path.DirectorySeparatorChar;
                if (!destino.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)
                    || !Regex.IsMatch(Path.GetFileName(destino), @"\A[a-f0-9]{32}\.jpg\z"))
                    throw new InvalidOperationException("No se elimina un archivo fuera de la prueba.");
                File.Delete(destino);
                string carpeta = Path.GetDirectoryName(destino);
                if (Directory.GetFileSystemEntries(carpeta).Length == 0) Directory.Delete(carpeta);
            }
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", anterior);
            bool eliminada = false;
            if (creada)
            {
                SqlConnection.ClearAllPools();
                using (var master = new SqlConnection(Maestra()))
                {
                    master.Open();
                    Ejecutar(master, "ALTER DATABASE [" + nombreDb + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + nombreDb + "];");
                    using (var verificar = new SqlCommand("SELECT DB_ID(@Nombre)", master))
                    { verificar.Parameters.AddWithValue("@Nombre", nombreDb); eliminada = verificar.ExecuteScalar() == DBNull.Value; }
                }
            }
            string informe = new JavaScriptSerializer().Serialize(new { Resultado = completo ? "Correcto" : "Fallido", Comprobaciones = pruebas, BaseTemporalEliminada = eliminada, ServidorTemporalDetenido = true, ArchivosTemporalesEliminados = archivos.Count });
            File.WriteAllText(Path.Combine(repositorio, "Pruebas", "TotalManagerHttp", "resultado-configuracion-locales.json"), informe, Encoding.UTF8);
            Console.WriteLine("Entorno temporal eliminado=" + eliminada);
        }
    }

    private static string Maestra() => "Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static void Verificar(bool condicion, string nombre)
    {
        if (!condicion) throw new InvalidOperationException("Fallo: " + nombre);
        pruebas.Add(nombre); Console.WriteLine("OK: " + nombre);
    }
    private static void Ejecutar(SqlConnection conexion, string sql) { using (var comando = new SqlCommand(sql, conexion)) comando.ExecuteNonQuery(); }
    private static object Escalar(string sql)
    {
        using (var conexion = new SqlConnection(cadena)) { conexion.Open(); using (var comando = new SqlCommand(sql, conexion)) return comando.ExecuteScalar(); }
    }
    private static void Rechaza(Action accion, string nombre)
    {
        try { accion(); }
        catch (UnauthorizedAccessException) { Verificar(true, nombre); return; }
        catch (ArgumentException) { Verificar(true, nombre); return; }
        throw new InvalidOperationException("Se aceptó: " + nombre);
    }
    private static void Preparar()
    {
        using (var conexion = new SqlConnection(cadena))
        {
            conexion.Open();
            string esquema = File.ReadAllText(Path.Combine(repositorio, "Pruebas", "RegistroHttp", "Esquema.sql")).Replace("BarberUP_HTTP_Test_", "BarberUP_TM_Test_");
            using (var comando = new SqlCommand(esquema, conexion)) { comando.Parameters.AddWithValue("@Marca", marca); comando.ExecuteNonQuery(); }
            foreach (string archivo in new[] { "07_Local_TurnosPorBarberia.sql", "08_Local_CuentasYClientesPorBarberia.sql", "09_Local_EnlacesDeRegistro.sql", "14_Local_ConfiguracionBarberias.sql", "14_Local_ConfiguracionBarberias.sql" })
                Ejecutar(conexion, File.ReadAllText(Path.Combine(repositorio, "BaseDeDatos", archivo)).Replace("N'BarberiaDB'", "N'" + nombreDb + "'"));
        }
    }
    private static void ProbarInicializacion()
    {
        string emailExistente = "existente-" + marca + "@example.test";
        new RegistroDatos().RegistrarCliente(new Cliente { Nombre="Existente", Apellido="Prueba", Telefono="1111222233", Email=emailExistente }, hash, 1);
        try { new InicializacionTotalManager().CrearPrimero(emailExistente, hash); throw new InvalidOperationException("Se promocionó una cuenta existente"); }
        catch (SqlException ex) { Verificar(ex.Number == 51002 && new UsuarioDatos().BuscarPorEmail(emailExistente).Perfil == PerfilUsuario.Cliente,
            "La inicialización no promociona una cuenta existente"); }
        managerId = new InicializacionTotalManager().CrearPrimero(emailManager, hash);
        var manager = new UsuarioDatos().BuscarTotalManagerPorId(managerId);
        Verificar(manager != null && manager.Perfil == PerfilUsuario.TotalManager && manager.BarberiaId == null && manager.ClienteId == null, "La herramienta inicializa un acceso global sin local ni ficha");
        try { new InicializacionTotalManager().CrearPrimero("segundo-" + marca + "@example.test", hash); throw new InvalidOperationException("Se creó otro TotalManager"); }
        catch (SqlException ex) { Verificar(ex.Number == 51001, "La inicialización no crea un segundo TotalManager"); }
        Rechaza(() => new InicializacionTotalManager().CrearPrimero("otro@example.test", "texto sin hash"), "La inicialización rechaza claves sin hash válido");
    }
    private static void IniciarServidor()
    {
        var inicio = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IIS Express", "iisexpress.exe"),
            "/path:\"" + Path.Combine(repositorio, "Web") + "\" /port:53621 /systray:false /clr:v4.0")
        { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        inicio.EnvironmentVariables["BARBERUP_DB_CONNECTION"] = cadena;
        iis = Process.Start(inicio); iis.OutputDataReceived += (_, e) => { }; iis.ErrorDataReceived += (_, e) => { }; iis.BeginOutputReadLine(); iis.BeginErrorReadLine();
    }
    private static HttpClient Cliente() => new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = true, MaxAutomaticRedirections = 8 })
        { BaseAddress = new Uri(origen), Timeout = TimeSpan.FromSeconds(60) };
    private sealed class Pagina { public int Codigo; public string Ruta, Html; public bool SinCache; }
    private static async Task<Pagina> Leer(HttpResponseMessage r)
    {
        using (r) return new Pagina { Codigo = (int)r.StatusCode, Ruta = r.RequestMessage.RequestUri.AbsolutePath, Html = await r.Content.ReadAsStringAsync(), SinCache = r.Headers.CacheControl != null && r.Headers.CacheControl.NoStore };
    }
    private static Task<Pagina> Get(HttpClient c, string ruta) => c.GetAsync(ruta).ContinueWith(t => Leer(t.GetAwaiter().GetResult())).Unwrap();
    private static async Task<Pagina> Post(HttpClient c, string ruta, Dictionary<string, string> datos)
    { using (var cuerpo = new FormUrlEncodedContent(datos)) return await Leer(await c.PostAsync(ruta, cuerpo)); }
    private static Dictionary<string, string> Campos(string html)
    {
        var resultado = new Dictionary<string, string>();
        foreach (Match input in Regex.Matches(html, "<input\\b[^>]*>", RegexOptions.IgnoreCase))
        {
            var atributos = Regex.Matches(input.Value, "(?<n>[\\w:-]+)\\s*=\\s*[\"'](?<v>[^\"']*)[\"']")
                .Cast<Match>().ToDictionary(m => m.Groups["n"].Value, m => WebUtility.HtmlDecode(m.Groups["v"].Value), StringComparer.OrdinalIgnoreCase);
            if (atributos.ContainsKey("type") && atributos["type"] == "hidden" && atributos.ContainsKey("name")) resultado[atributos["name"]] = atributos.ContainsKey("value") ? atributos["value"] : "";
        }
        if (!resultado.ContainsKey("__VIEWSTATE")) throw new InvalidOperationException("No hay formulario WebForms válido.");
        return resultado;
    }
    private static async Task<Pagina> Login(HttpClient c, string email)
    {
        var p = await Get(c, "/Ingresar.aspx"); var d = Campos(p.Html);
        d[Prefijo + "txtEmail"] = email; d[Prefijo + "txtPassword"] = clave; d[Prefijo + "btnIngresar"] = "Ingresar";
        return await Post(c, "/Ingresar.aspx", d);
    }
    private static Dictionary<string, string> Alta(Pagina p, string slug, string admin, string recepcion = "")
    {
        var d = Campos(p.Html); d["txtNombre"] = slug.StartsWith("norte") ? "Estudio Norte" : "Taller Sur"; d["txtSlug"] = slug;
        d["txtEmailAdmin"] = admin; d["txtClaveAdmin"] = clave; d["txtConfirmarAdmin"] = clave;
        d["txtEmailRecepcion"] = recepcion; d["txtClaveRecepcion"] = recepcion.Length == 0 ? "" : clave; d["txtConfirmarRecepcion"] = recepcion.Length == 0 ? "" : clave;
        d["btnCrear"] = "Crear local y accesos"; d["BarberiaId"] = "2"; d["Perfil"] = "4"; d["TotalManagerId"] = "999999";
        return d;
    }

    private static async Task ProbarHttp()
    {
        using (var anonimo = Cliente())
        using (var manager = Cliente())
        using (var administradorA = Cliente())
        using (var recepcionista = Cliente())
        using (var administradorB = Cliente())
        {
            Pagina inicio = null;
            for (int i = 0; i < 20; i++)
            {
                try { inicio = await Get(anonimo, "/TotalManager.aspx"); break; }
                catch (HttpRequestException) { await Task.Delay(300); }
            }
            Verificar(inicio != null && inicio.Codigo == 200 && inicio.Ruta.EndsWith("/Ingresar.aspx"), "TotalManager exige iniciar sesión");
            var panel = await Login(manager, emailManager);
            Verificar(panel.Codigo == 200 && panel.Ruta == "/TotalManager.aspx" && panel.SinCache, "El login global abre TotalManager sin caché");
            Verificar((await Get(manager, "/")).Ruta == "/TotalManager.aspx", "TotalManager vuelve a su panel desde la entrada general");
            Verificar(!panel.Html.Contains(hash) && !panel.Html.Contains(clave), "La página no expone claves ni hashes");
            var invalida = Alta(panel, "Enlace INVÁLIDO", adminA, recepcionA);
            var rechazo = await Post(manager, "/TotalManager.aspx", invalida);
            Verificar(rechazo.Codigo == 200 && (int)Escalar("SELECT COUNT(*) FROM dbo.Barberias") == 3, "El alta valida el enlace antes de guardar");

            panel = await Get(manager, "/TotalManager.aspx");
            var altaA = await Post(manager, "/TotalManager.aspx", Alta(panel, ("norte-" + marca).ToUpperInvariant(), adminA, recepcionA));
            localA = (int)Escalar("SELECT Id FROM dbo.Barberias WHERE Slug='norte-" + marca + "'");
            Verificar(altaA.Codigo == 200 && WebUtility.HtmlDecode(altaA.Html).Contains("La barbería y sus accesos ya están creados.") && localA > 3, "El formulario crea la barbería y ambos accesos");
            Verificar(altaA.Html.Contains("/b/norte-" + marca) && !altaA.Html.Contains("/b/NORTE-"), "El enlace ingresado con mayúsculas se guarda en minúsculas");
            Verificar((int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios WHERE BarberiaId=" + localA + " AND Perfil IN(2,3) AND ClienteId IS NULL") == 2, "Las cuentas reciben roles locales fijos pese a campos manipulados");
            var altaB = await Post(manager, "/TotalManager.aspx", Alta(await Get(manager, "/TotalManager.aspx"), "sur-" + marca, adminB));
            localB = (int)Escalar("SELECT Id FROM dbo.Barberias WHERE Slug='sur-" + marca + "'");
            Verificar(altaB.Codigo == 200 && (int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios WHERE BarberiaId=" + localB) == 1, "Recepción opcional no crea una cuenta vacía");
            var bloques = Regex.Matches(altaB.Html, "<article\\b.*?</article>", RegexOptions.Singleline).Cast<Match>().Select(m => m.Value).ToArray();
            string detalleA = bloques.Single(b => b.Contains("/b/norte-" + marca));
            string detalleB = bloques.Single(b => b.Contains("/b/sur-" + marca));
            Verificar(detalleA.Contains(adminA) && detalleA.Contains(recepcionA) && !detalleA.Contains(adminB), "El detalle A agrupa únicamente las cuentas de su equipo");
            Verificar(detalleB.Contains(adminB) && !detalleB.Contains(adminA) && !detalleB.Contains(recepcionA), "El detalle B conserva su propia cuenta de Administración");
            Verificar(!altaB.Html.Contains(hash) && !altaB.Html.Contains(clave) && !altaB.Html.Contains(emailManager)
                && !altaB.Html.Contains("existente-" + marca + "@example.test"), "El detalle no publica claves ni correos de clientes o de la cuenta global");
            GuardarVista(altaB.Html);
            var duplicado = await Post(manager, "/TotalManager.aspx", Alta(await Get(manager, "/TotalManager.aspx"), "norte-" + marca, "nuevo-" + marca + "@example.test"));
            Verificar(duplicado.Codigo == 200 && WebUtility.HtmlDecode(duplicado.Html).Contains("Ese enlace ya está en uso") && (int)Escalar("SELECT COUNT(*) FROM dbo.Barberias") == 5, "Un enlace duplicado no deja altas parciales");
            var admin = await Login(administradorA, adminA);
            Verificar(admin.Codigo == 200 && admin.Ruta.EndsWith("/Administracion.aspx"), "El administrador entregado ingresa a su panel");
            var recepcion = await Login(recepcionista, recepcionA);
            Verificar(recepcion.Codigo == 200 && recepcion.Ruta.EndsWith("/Recepcion.aspx"), "La cuenta entregada de Recepción ingresa a su pantalla");
            Verificar((await Login(administradorB, adminB)).Ruta.EndsWith("/Administracion.aspx"), "El segundo administrador ingresa a su propio local");
            Verificar((await Get(administradorA, "/TotalManager.aspx?Perfil=4")).Codigo == 403 && (await Get(recepcionista, "/TotalManager.aspx")).Codigo == 403, "Las cuentas locales no acceden a TotalManager");
            Verificar((await Get(manager, "/GestionBarberos.aspx")).Codigo == 403, "TotalManager no obtiene un local implícito para editar barberos");
            using (var otroManager = Cliente())
            {
                await Login(otroManager, emailManager);
                var cruzado = await Post(otroManager, "/TotalManager.aspx", Alta(await Get(manager, "/TotalManager.aspx"), "cruzado-" + marca, "cruzado-" + marca + "@example.test"));
                Verificar((cruzado.Codigo == 400 || cruzado.Codigo == 500) && (int)Escalar("SELECT COUNT(*) FROM dbo.Barberias") == 5, "Un formulario global no se reutiliza desde otra sesión");
            }
            await ProbarFoto(administradorA);
            await ProbarAltaCliente(recepcionista);
            var detalles = new GestionBarberiasDatos().ListarDetalles(managerId);
            var resumenA = detalles.Single(b => b.Id == localA);
            var resumenB = detalles.Single(b => b.Id == localB);
            Verificar(resumenA.Clientes == 1 && resumenA.Barberos == 1 && resumenA.Servicios == 0 && resumenA.Turnos == 0
                && resumenB.Clientes == 0 && resumenB.Barberos == 0, "Los recuentos del panel respetan el local de cada registro");
            var estado = await CambiarEstado(manager, "norte-" + marca);
            Verificar(estado.Codigo == 200 && (bool)Escalar("SELECT Activo FROM dbo.Barberias WHERE Id=" + localA) == false, "TotalManager pausa el local mediante su formulario");
            Verificar((await Get(administradorA, "/Administracion.aspx")).Codigo == 403, "La pausa invalida la sesión previa del administrador");
            Verificar((await Get(anonimo, "/b/norte-" + marca)).Codigo == 404 && (await Get(administradorB, "/Administracion.aspx")).Codigo == 200, "La pausa bloquea el enlace propio y conserva el otro local");
            await CambiarEstado(manager, "norte-" + marca);
            Verificar((await Login(administradorA, adminA)).Ruta.EndsWith("/Administracion.aspx"), "La reactivación permite ingresar nuevamente");
        }
    }

    private static async Task ProbarEntradaGeneral()
    {
        Escalar("UPDATE dbo.Barberias SET Activo=CASE WHEN Id IN(" + localA + "," + localB + ") THEN 1 ELSE 0 END");
        using (var visita = Cliente())
            Verificar((await Get(visita, "/")).Ruta == "/Ingresar.aspx", "Con dos locales activos, la entrada general no elige uno");
        Escalar("UPDATE dbo.Barberias SET Activo=0 WHERE Id=" + localB);
        using (var visita = Cliente())
        {
            var pagina = await Get(visita, "/");
            Verificar(pagina.Codigo == 200 && pagina.Ruta == "/b/norte-" + marca, "Con un solo local activo, la entrada general abre su inicio");
            Verificar((await Get(visita, "/Ingresar.aspx")).Ruta == "/Ingresar.aspx"
                && (await Get(visita, "/MiCuenta.aspx")).Ruta == "/Ingresar.aspx", "El ingreso general sigue disponible con un solo local");
        }
    }

    private static async Task<Pagina> CambiarEstado(HttpClient c, string slug)
    {
        var p = await Get(c, "/TotalManager.aspx");
        string bloque = Regex.Matches(p.Html, "<article\\b.*?</article>", RegexOptions.Singleline).Cast<Match>().Single(m => m.Value.Contains("/b/" + slug)).Value;
        var boton = Regex.Match(bloque, "<input[^>]*name=\"(?<n>[^\"]*btnEstado)\"[^>]*value=\"(?<v>[^\"]*)\"", RegexOptions.Singleline);
        var d = Campos(p.Html); d[WebUtility.HtmlDecode(boton.Groups["n"].Value)] = WebUtility.HtmlDecode(boton.Groups["v"].Value);
        return await Post(c, "/TotalManager.aspx", d);
    }

    private static async Task<Pagina> Multipart(HttpClient c, string ruta, Dictionary<string, string> datos, byte[] foto)
    {
        using (var cuerpo = new MultipartFormDataContent())
        {
            foreach (var campo in datos) cuerpo.Add(new StringContent(campo.Value), campo.Key);
            if (foto != null) { var contenido = new ByteArrayContent(foto); contenido.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg"); cuerpo.Add(contenido, Prefijo + "fuFoto", "foto.jpg"); }
            return await Leer(await c.PostAsync(ruta, cuerpo));
        }
    }
    private static Dictionary<string, string> DatosBarbero(Pagina p)
    {
        var d = Campos(p.Html); d[Prefijo + "txtNombre"] = "Foto Norte " + marca; d[Prefijo + "txtApellido"] = "Equipo";
        d[Prefijo + "txtEspecialidad"] = "Corte"; d[Prefijo + "txtDescripcion"] = "Prueba aislada";
        d[Prefijo + "hfFotoActual"] = "~/Imagenes/Barberos/2/foto-ajena.jpg";
        return d;
    }
    private static async Task ProbarFoto(HttpClient admin)
    {
        var p = await Get(admin, "/GestionBarberos.aspx"); var nuevo = Campos(p.Html); nuevo[Prefijo + "btnNuevo"] = "Nuevo barbero";
        p = await Post(admin, "/GestionBarberos.aspx", nuevo);
        byte[] imagen;
        using (var bitmap = new Bitmap(40,40)) using (var flujo = new MemoryStream()) { bitmap.Save(flujo, ImageFormat.Jpeg); imagen = flujo.ToArray(); }
        var d = DatosBarbero(p); d[Prefijo + "btnAlta"] = "Guardar";
        p = await Multipart(admin, "/GestionBarberos.aspx?BarberiaId=2", d, imagen);
        string ruta = Escalar("SELECT FotoUrl FROM dbo.Barberos WHERE BarberiaId=" + localA + " AND Nombre=N'Foto Norte " + marca + "'") as string;
        Verificar(p.Codigo == 200 && RutasFotosBarberos.EsNuevaPropia(ruta, localA), "Carga multipart real guarda la foto en su local e ignora la ruta manipulada");
        string fisica = Path.GetFullPath(Path.Combine(repositorio, "Web", ruta.Substring(2).Replace('/', Path.DirectorySeparatorChar)));
        archivos.Add(fisica);
        using (var publico = Cliente())
            Verificar((await Get(publico, ruta.Substring(1))).Codigo == 200, "La foto del equipo se sirve como contenido público");
        var listado = await Get(admin, "/GestionBarberos.aspx");
        d = Campos(listado.Html); d["__EVENTTARGET"] = Prefijo + "dgvBarberos"; d["__EVENTARGUMENT"] = "Select$0";
        p = await Post(admin, "/GestionBarberos.aspx", d);
        d = DatosBarbero(p); d[Prefijo + "btnModificacion"] = "Guardar cambios";
        p = await Multipart(admin, "/GestionBarberos.aspx", d, null);
        Verificar(p.Codigo == 200 && (string)Escalar("SELECT FotoUrl FROM dbo.Barberos WHERE BarberiaId=" + localA + " AND Nombre=N'Foto Norte " + marca + "'") == ruta, "Editar sin cargar otra foto conserva la referencia de SQL");
        listado = await Get(admin, "/GestionBarberos.aspx"); d = Campos(listado.Html); d["__EVENTTARGET"] = Prefijo + "dgvBarberos"; d["__EVENTARGUMENT"] = "Select$0";
        p = await Post(admin, "/GestionBarberos.aspx", d);
        d = DatosBarbero(p); d[Prefijo + "hfIdBarbero"] = "1"; d[Prefijo + "btnModificacion"] = "Guardar cambios";
        p = await Multipart(admin, "/GestionBarberos.aspx", d, imagen);
        Verificar(p.Codigo == 200 && WebUtility.HtmlDecode(p.Html).Contains("No se encontró el barbero.")
            && Directory.GetFiles(Path.GetDirectoryName(fisica)).Length == 1, "Un ID ajeno se rechaza antes de escribir otra foto");
    }
    private static async Task ProbarAltaCliente(HttpClient recepcion)
    {
        var p = await Get(recepcion, "/NuevoCliente.aspx"); var d = Campos(p.Html);
        string email = "cliente-" + marca + "@example.test";
        d[Prefijo + "txtNombre"] = "Cliente Norte"; d[Prefijo + "txtApellido"] = "Prueba"; d[Prefijo + "txtTelefono"] = "1111222233";
        d[Prefijo + "txtEmail"] = email; d[Prefijo + "txtPassword"] = clave; d[Prefijo + "txtConfirmarPassword"] = clave;
        d[Prefijo + "btnGuardarCliente"] = "Guardar"; d["BarberiaId"] = localB.ToString(); d["Perfil"] = "4";
        p = await Post(recepcion, "/NuevoCliente.aspx?BarberiaId=" + localB, d);
        var usuario = new UsuarioDatos().BuscarPorEmail(email);
        Verificar(p.Codigo == 200 && p.Ruta.EndsWith("/ReservarTurno.aspx") && usuario != null
            && usuario.Perfil == PerfilUsuario.Cliente && usuario.BarberiaId == localA && usuario.Cliente.BarberiaId == localA,
            "Recepción crea por HTTP una cuenta y ficha Cliente del mismo local");
        using (var cliente = Cliente())
        {
            Verificar((await Login(cliente,email)).Ruta.EndsWith("/mi-cuenta"), "El cliente dado de alta por Recepción ingresa a su cuenta");
            Verificar((await Get(cliente,"/TotalManager.aspx")).Codigo == 403, "Un cliente no abre el panel global");
        }
    }
    private static void GuardarVista(string html)
    {
        html = Regex.Replace(html, "<input[^>]*type=\"hidden\"[^>]*>", "", RegexOptions.IgnoreCase);
        string estilos = File.ReadAllText(Path.Combine(repositorio,"Web","Content","estilos.css"))
            + File.ReadAllText(Path.Combine(repositorio,"Web","Content","total-manager.css"));
        string fuente = new Uri(Path.Combine(repositorio,"Web","Content","fonts","Manrope-variable.ttf")).AbsoluteUri;
        estilos = estilos.Replace("url(\"fonts/Manrope-variable.ttf\")", "url(\"" + fuente + "\")");
        html = Regex.Replace(html,"<link[^>]*rel=\"stylesheet\"[^>]*>", "",RegexOptions.IgnoreCase);
        html = Regex.Replace(html,"<script\\b.*?</script>", "",RegexOptions.Singleline|RegexOptions.IgnoreCase);
        html = Regex.Replace(html, "<form\\b[^>]*>", "<div>", RegexOptions.IgnoreCase).Replace("</form>", "</div>");
        html = Regex.Replace(html, "<input\\b", "<input disabled", RegexOptions.IgnoreCase);
        html = html.Replace("<main", "<p style=\"margin:20px;color:#e5b842;text-align:center\">Vista de prueba sin conexión. Los formularios están deshabilitados.</p><main");
        html = html.Replace("</head>","<style>"+estilos+"</style></head>");
        File.WriteAllText(Path.Combine(repositorio,"Pruebas","TotalManagerHttp","vista-panel.html"),html,Encoding.UTF8);
    }
    private static void ProbarTransaccionYPermisos()
    {
        var datos = new GestionBarberiasDatos();
        var alta = new AltaBarberia { Nombre="Prueba",Slug="prueba-"+marca,EmailAdministracion="prueba-"+marca+"@example.test",HashAdministracion=hash };
        int adminId = new UsuarioDatos().BuscarPorEmail(adminA).Id;
        Rechaza(()=>datos.Listar(adminId), "SQL rechaza el listado global para un administrador local");
        Rechaza(()=>datos.ListarDetalles(adminId), "SQL rechaza los correos y detalles globales para un administrador local");
        Rechaza(()=>datos.Crear(adminId,alta), "SQL rechaza altas de locales desde un administrador local");
        Rechaza(()=>datos.CambiarEstado(adminId,localA,false), "SQL rechaza pausas desde un administrador local");
        alta.EmailAdministracion=adminA;
        Rechaza(()=>datos.Crear(managerId,alta), "Un correo existente no se promociona ni se reasigna");
        alta.EmailAdministracion="rollback-admin-"+marca+"@example.test";
        alta.EmailRecepcion="rollback-recepcion-"+marca+"@example.test";alta.HashRecepcion=hash;
        using(var conexion=new SqlConnection(cadena))
        {
            conexion.Open();
            Ejecutar(conexion,"CREATE TRIGGER dbo.TR_PruebaRechazarRecepcion ON dbo.Usuarios AFTER INSERT AS BEGIN IF EXISTS(SELECT 1 FROM inserted WHERE EmailAcceso=N'"+alta.EmailRecepcion+"') THROW 51012,'Fallo de recepción de prueba',1; END;");
            try { datos.Crear(managerId,alta);throw new InvalidOperationException("No hubo rollback"); }
            catch(SqlException ex) {Verificar(ex.Number==51012,"Se simula un fallo al crear la segunda cuenta");}
            Verificar((int)Escalar("SELECT COUNT(*) FROM dbo.Barberias WHERE Slug='"+alta.Slug+"'")==0
                && (int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios WHERE EmailAcceso='"+alta.EmailAdministracion+"'")==0,
                "El fallo de Recepción revierte también el local y Administración");
            Ejecutar(conexion,"DROP TRIGGER dbo.TR_PruebaRechazarRecepcion;");
        }
    }
    private static async Task ProbarRevocacion()
    {
        using(var manager=Cliente())
        {
            await Login(manager,emailManager);
            using(var conexion=new SqlConnection(cadena)) {conexion.Open();Ejecutar(conexion,"DELETE dbo.Usuarios WHERE Id="+managerId+" AND Perfil=4 AND BarberiaId IS NULL;");}
            Verificar((await Get(manager,"/TotalManager.aspx")).Codigo==403,"La sesión global se rechaza al revocar la cuenta en SQL");
            Rechaza(()=>new GestionBarberiasDatos().Listar(managerId),"La capa Datos también rechaza la cuenta global revocada");
        }
    }
}
