using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using System.Web.Script.Serialization;
using System.Xml.Linq;
using Datos;
using Microsoft.IdentityModel.Tokens;
using Notificaciones;
using Aplicación_de_turnos_Barberia;

internal static class Program
{
    private static readonly string Db = "BarberUP_Job_Test_" + Guid.NewGuid().ToString("N").Substring(0, 12);
    private const string Master = "Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private const string Destino = "https://barberup.example.test/ProcesarAvisos.ashx";
    private static readonly string ClaveActual = Clave(), ClaveSiguiente = Clave(), ClaveAjena = Clave();
    private static readonly byte[] Cuerpo = Encoding.UTF8.GetBytes("{}");
    private static readonly List<string> Pruebas = new List<string>();
    private static readonly string[] Variables = { "BARBERUP_DB_CONNECTION", "BARBERUP_JOB_ENABLED", "BARBERUP_JOB_URL", "BARBERUP_JOB_MODE",
        "BARBERUP_QSTASH_CURRENT_SIGNING_KEY", "BARBERUP_QSTASH_NEXT_SIGNING_KEY", "BARBERUP_MAIL_ENABLED", "BARBERUP_JOB_WHATSAPP_IDS" };
    private static string cadena;
    private static ConfiguracionProgramadorAvisos configuracion;

    private static int Main()
    {
        bool creada = false, correcto = false, eliminada = false;
        var anteriores = Variables.ToDictionary(v => v, Environment.GetEnvironmentVariable);
        try
        {
            if (!File.Exists("Web/Web.csproj") || !Regex.IsMatch(Db, @"\ABarberUP_Job_Test_[a-f0-9]{12}\z")) throw new InvalidOperationException("Ejecutar desde la raiz del repositorio.");
            ConfigurarEntorno();
            configuracion = ConfiguracionProgramadorAvisos.Cargar();
            ProbarFirmas();
            ProbarHttpSinSql().GetAwaiter().GetResult();
            using (var c = new SqlConnection(Master)) { c.Open(); Ejecutar(c, "CREATE DATABASE [" + Db + "];"); creada = true; }
            cadena = new SqlConnectionStringBuilder(Master) { InitialCatalog = Db }.ConnectionString;
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", cadena);
            Preparar();
            ProbarSql().GetAwaiter().GetResult();
            ProbarEjecutor().GetAwaiter().GetResult();
            ProbarHttpConSql().GetAwaiter().GetResult();
            ProbarIis().GetAwaiter().GetResult();
            correcto = true;
            Console.WriteLine("Comprobaciones=" + Pruebas.Count);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("No se completo la prueba: " + ex.GetType().Name); Console.Error.WriteLine(ex.StackTrace); return 1; }
        finally
        {
            foreach (var par in anteriores) Environment.SetEnvironmentVariable(par.Key, par.Value);
            if (creada && Regex.IsMatch(Db, @"\ABarberUP_Job_Test_[a-f0-9]{12}\z"))
            {
                SqlConnection.ClearAllPools();
                using (var c = new SqlConnection(Master))
                { c.Open(); Ejecutar(c, "ALTER DATABASE [" + Db + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + Db + "];"); eliminada = true; }
            }
            File.WriteAllText("Pruebas/ProgramadorAvisos/resultado.json", new JavaScriptSerializer().Serialize(new
            { Correcto = correcto, Pruebas, BaseTemporalEliminada = eliminada, HostingModificado = false, MensajesReales = 0 }), new UTF8Encoding(true));
            Console.WriteLine("Base temporal eliminada=" + eliminada);
        }
    }

    private static string Clave() { byte[] datos = new byte[64]; using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(datos); return Convert.ToBase64String(datos); }
    private static void Ok(bool valor, string nombre)
    { if (!valor) { Console.Error.WriteLine("Fallo: " + nombre); throw new InvalidOperationException("Comprobacion no superada."); } Pruebas.Add(nombre); Console.WriteLine("OK: " + nombre); }
    private static void ConfigurarEntorno()
    {
        Environment.SetEnvironmentVariable("BARBERUP_JOB_ENABLED", "true");
        Environment.SetEnvironmentVariable("BARBERUP_JOB_URL", Destino);
        Environment.SetEnvironmentVariable("BARBERUP_JOB_MODE", "verificar");
        Environment.SetEnvironmentVariable("BARBERUP_QSTASH_CURRENT_SIGNING_KEY", ClaveActual);
        Environment.SetEnvironmentVariable("BARBERUP_QSTASH_NEXT_SIGNING_KEY", ClaveSiguiente);
        Environment.SetEnvironmentVariable("BARBERUP_MAIL_ENABLED", "false");
        Environment.SetEnvironmentVariable("BARBERUP_JOB_WHATSAPP_IDS", "");
        Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", "configuracion deliberadamente invalida");
    }

    private static string Firma(string clave = null, string emisor = "Upstash", string destino = Destino, byte[] cuerpo = null,
        int comienzaSegundos = -10, int venceSegundos = 300, string algoritmo = SecurityAlgorithms.HmacSha256, bool cuerpoArreglo = false, bool sinNbf = false)
    {
        cuerpo = cuerpo ?? Cuerpo;
        string huella;
        using (var sha = SHA256.Create()) huella = Base64UrlEncoder.Encode(sha.ComputeHash(cuerpo));
        var declaraciones = new[] { new Claim("sub", destino), new Claim("body", huella), new Claim("jti", Guid.NewGuid().ToString("N")) };
        var token = new JwtSecurityToken(emisor, null, declaraciones, DateTime.UtcNow.AddSeconds(comienzaSegundos), DateTime.UtcNow.AddSeconds(venceSegundos),
            algoritmo == "none" ? null : new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave ?? ClaveActual)), algoritmo));
        if (cuerpoArreglo) token.Payload["body"] = new[] { huella };
        if (sinNbf) token.Payload.Remove("nbf");
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    private static AutorizacionProgramadorAvisos Autorizar(string firma = null)
    { return new VerificadorQStash(configuracion).Verificar(firma ?? Firma(), Cuerpo) ?? throw new InvalidOperationException("La firma ficticia no se valido."); }

    private static void ProbarFirmas()
    {
        var verificar = new VerificadorQStash(configuracion);
        Ok(verificar.Verificar(Firma(), Cuerpo) != null, "Acepta una firma HS256 valida con la clave actual");
        Ok(verificar.Verificar(Firma(ClaveSiguiente), Cuerpo) != null, "Acepta la siguiente clave para la rotacion");
        Ok(verificar.Verificar(Firma(ClaveAjena), Cuerpo) == null, "Rechaza la clave de otra cuenta");
        Ok(verificar.Verificar(Firma(emisor: "Otro"), Cuerpo) == null, "Rechaza un emisor diferente");
        Ok(verificar.Verificar(Firma(destino: "https://otro.example.test/ProcesarAvisos.ashx"), Cuerpo) == null, "Vincula la firma con el destino configurado");
        Ok(verificar.Verificar(Firma(destino: Destino + "?local=2"), Cuerpo) == null, "Rechaza un destino con parametros de otra operacion");
        Ok(verificar.Verificar(Firma(comienzaSegundos: -120, venceSegundos: -60), Cuerpo) == null, "Rechaza una firma vencida");
        Ok(verificar.Verificar(Firma(comienzaSegundos: 120, venceSegundos: 300), Cuerpo) == null, "Rechaza una firma que aun no es valida");
        Ok(verificar.Verificar(Firma(venceSegundos: 1200), Cuerpo) == null, "Rechaza autorizaciones de duracion excesiva");
        Ok(verificar.Verificar(Firma(), Encoding.UTF8.GetBytes("{}\n")) == null, "Comprueba el cuerpo crudo sin normalizarlo");
        Ok(verificar.Verificar(Firma(algoritmo: SecurityAlgorithms.HmacSha384), Cuerpo) == null, "Solo admite el algoritmo esperado");
        Ok(verificar.Verificar(Firma(algoritmo: "none"), Cuerpo) == null, "Rechaza tokens sin firma");
        Ok(verificar.Verificar(Firma(cuerpoArreglo: true), Cuerpo) == null, "El hash del cuerpo debe ser un texto y no un arreglo");
        Ok(verificar.Verificar(Firma(sinNbf: true), Cuerpo) == null, "La autorizacion debe indicar desde cuando es valida");
        Ok(verificar.Verificar("no.es.un.jwt", Cuerpo) == null && verificar.Verificar(new string('a', 8193), Cuerpo) == null, "Acota y rechaza cabeceras malformadas");
        Ok(TareasAvisosServidor.Crear(_ => null).Count == 0, "Los canales estan desactivados por defecto sin consultar secretos locales");
        Ok(!configuracion.ProcesarEnvios, "La puesta en marcha comienza en modo de verificacion sin envios");
        Ok(typeof(ProcesadorCorreos).GetMethod("Procesar",new[] {typeof(int)}) != null
            && typeof(ProcesadorRecordatoriosWhatsApp).GetMethod("ProcesarAsync",new[] {typeof(int)}) != null
            && typeof(EnviadorSmtp).GetConstructor(new[] {typeof(ConfiguracionCorreo)}) != null,
            "Se conservan las firmas publicas usadas por las herramientas anteriores");
        var activas = TareasAvisosServidor.Crear(n => n == "BARBERUP_MAIL_ENABLED" ? "true" : n == "BARBERUP_JOB_WHATSAPP_IDS" ? "2,1,2" : n == "BARBERUP_WHATSAPP_1_ENABLED" ? "true" : null);
        Ok(activas.Select(t => t.Nombre).SequenceEqual(new[] { "recuperacion", "recordatorios", "whatsapp:1" }), "Construye canales independientes y solo locales habilitados explicitamente");
        var errorWhatsApp = TareasAvisosServidor.Crear(n => n == "BARBERUP_MAIL_ENABLED" ? "true" : n == "BARBERUP_JOB_WHATSAPP_IDS" ? "dato invalido" : null);
        Ok(errorWhatsApp.Select(t => t.Nombre).SequenceEqual(new[] { "recuperacion", "recordatorios", "configuracion-whatsapp" }),
            "Una lista WhatsApp mal configurada conserva las tareas independientes de correo");
        var valoresCorreo = new Dictionary<string,string> {
            ["BARBERUP_MAIL_ENABLED"]="true",["BARBERUP_MAIL_HOST"]="smtp.example.test",["BARBERUP_MAIL_PORT"]="465",
            ["BARBERUP_MAIL_FROM"]="pruebas@example.test",["BARBERUP_MAIL_PASSWORD"]="ficticia",
            ["BARBERUP_PUBLIC_URL"]="https://barberup.example.test/",["BARBERUP_RESET_KEY"]=Convert.ToBase64String(new byte[32]) };
        var correo = ConfiguracionCorreo.Cargar(n => valoresCorreo.TryGetValue(n,out var v)?v:null);
        var transporte = new TransporteCorreoProhibido();
        Ok(new ProcesadorCorreos(correo,transporte).Procesar(1,()=>false)==0
            && new ProcesadorRecordatorios(correo,transporte).Procesar(1,()=>false)==0,
            "Un presupuesto agotado no consulta SQL ni inicia transportes de correo");
        Ok(new ProcesadorRecordatoriosWhatsApp(1,new TransporteWhatsAppProhibido()).ProcesarAsync(1,()=>false).GetAwaiter().GetResult()==0,
            "Un presupuesto agotado no consulta SQL ni inicia WhatsApp");
    }

    private static void Ejecutar(SqlConnection c, string sql) { using (var q = new SqlCommand(sql, c) { CommandTimeout = 60 }) q.ExecuteNonQuery(); }
    private static void Sql(string sql) { using (var c = new SqlConnection(cadena)) { c.Open(); Ejecutar(c, sql); } }
    private static object Escalar(string sql) { using (var c = new SqlConnection(cadena)) using (var q = new SqlCommand(sql, c)) { c.Open(); return q.ExecuteScalar(); } }
    private static void Preparar()
    {
        string Adaptar(string sql) => sql.Replace("db_ad2132_barberup", Db);
        foreach (var lote in Regex.Split(Adaptar(File.ReadAllText("BaseDeDatos/05_Hosting_Esquema.sql")), @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(lote)) Sql(lote);
        Sql(Adaptar(File.ReadAllText("BaseDeDatos/Hosting/02_Actualizar.sql")));
        string esquema = Adaptar(File.ReadAllText("BaseDeDatos/Hosting/04_ProgramadorAvisos.sql"));
        Sql(esquema); Sql(esquema);
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.ProgramadorAvisosEstado;") == 1, "El esquema es idempotente y mantiene una sola fila de control");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios;") == 0 && (int)Escalar("SELECT COUNT(*) FROM dbo.Turnos;") == 0, "Preparar el programador no crea cuentas ni reservas");
    }
    private static void LiberarTiempo() => Sql("UPDATE dbo.ProgramadorAvisosEstado SET ProximaEjecucionUtc='20000101',ReservaId=NULL,ReservaHastaUtc=NULL WHERE Id=1;");

    private static async Task ProbarSql()
    {
        var datos = new ProgramadorAvisosDatos();
        var permiso = Autorizar();
        var inicial = datos.IntentarIniciar(permiso.HuellaFirma, permiso.VenceUtc);
        Ok(inicial.Permitido && inicial.ReservaId != Guid.Empty, "Reserva una ejecucion con reloj y estado SQL");
        var repetida = datos.IntentarIniciar(permiso.HuellaFirma, permiso.VenceUtc);
        Ok(!repetida.Permitido && repetida.Repetido, "La misma firma no vuelve a ejecutar el trabajo");
        datos.Finalizar(inicial.ReservaId, "recuperacion", false);
        var otra = Autorizar();
        Ok(!datos.IntentarIniciar(otra.HuellaFirma, otra.VenceUtc).Permitido, "Finalizar no elimina el intervalo minimo entre ejecuciones");
        LiberarTiempo();
        var autorizaciones = Enumerable.Range(0, 12).Select(_ => Autorizar()).ToArray();
        var resultados = await Task.WhenAll(autorizaciones.Select(a => Task.Run(() => datos.IntentarIniciar(a.HuellaFirma, a.VenceUtc))));
        Ok(resultados.Count(r => r.Permitido) == 1, "Doce llamadas concurrentes solo reservan una ejecucion");
        var ganador = resultados.Single(r => r.Permitido);
        datos.Finalizar(Guid.NewGuid(), "whatsapp:2", true);
        Ok((Guid)Escalar("SELECT ReservaId FROM dbo.ProgramadorAvisosEstado WHERE Id=1;") == ganador.ReservaId, "Una reserva ajena no puede liberar la ejecucion vigente");
        datos.Finalizar(ganador.ReservaId, "recordatorios", false);
        LiberarTiempo();
        Ok(datos.IntentarIniciar(permiso.HuellaFirma, permiso.VenceUtc).Repetido, "Una firma vieja sigue rechazada despues de otras ejecuciones");
        var nueva = Autorizar(); var antigua = datos.IntentarIniciar(nueva.HuellaFirma, nueva.VenceUtc);
        Sql("UPDATE dbo.ProgramadorAvisosEstado SET ProximaEjecucionUtc='20000101',ReservaHastaUtc=DATEADD(MINUTE,-1,SYSUTCDATETIME()) WHERE Id=1;");
        var relevo = Autorizar(); var recuperada = datos.IntentarIniciar(relevo.HuellaFirma, relevo.VenceUtc);
        Ok(recuperada.Permitido && recuperada.ReservaId != antigua.ReservaId, "Una reserva abandonada puede recuperarse al vencer");
        datos.Finalizar(antigua.ReservaId, "recuperacion", true);
        Ok((Guid)Escalar("SELECT ReservaId FROM dbo.ProgramadorAvisosEstado WHERE Id=1;") == recuperada.ReservaId, "El proceso anterior no puede cerrar el relevo");
        datos.Finalizar(recuperada.ReservaId, "whatsapp:1", false);
    }

    private static async Task ProbarEjecutor()
    {
        LiberarTiempo();
        var vistos = new List<string>();
        var tareas = new[] {
            new TareaAvisoProgramado("recuperacion", _ => { vistos.Add("recuperacion"); throw new InvalidOperationException("Fallo ficticio."); }),
            new TareaAvisoProgramado("recordatorios", _ => { vistos.Add("recordatorios"); return Task.FromResult(1); }),
            new TareaAvisoProgramado("whatsapp:1", _ => { vistos.Add("whatsapp:1"); return Task.FromResult(1); }) };
        var permiso = Autorizar();
        var resultado = await new EjecutorAvisosProgramados().EjecutarAsync(permiso, tareas);
        Ok(resultado.Errores == 1 && resultado.Aceptados == 2 && vistos.Count == 3, "Un fallo de correo no bloquea los otros canales");
        int cantidad = vistos.Count;
        await new EjecutorAvisosProgramados().EjecutarAsync(permiso, tareas);
        Ok(vistos.Count == cantidad, "Repetir la llamada HTTP no repite los transportes");
        LiberarTiempo();
        Sql("UPDATE dbo.ProgramadorAvisosEstado SET UltimaTarea='recuperacion' WHERE Id=1;");
        vistos.Clear(); bool seguir = true;
        var rotacion = new[] {
            new TareaAvisoProgramado("recuperacion", _ => { vistos.Add("recuperacion"); seguir=false; return Task.FromResult(0); }),
            new TareaAvisoProgramado("recordatorios", _ => { vistos.Add("recordatorios"); seguir=false; return Task.FromResult(0); }),
            new TareaAvisoProgramado("whatsapp:1", _ => { vistos.Add("whatsapp:1"); seguir=false; return Task.FromResult(0); }) };
        await new EjecutorAvisosProgramados().EjecutarAsync(Autorizar(), rotacion, () => seguir);
        Ok(vistos.SequenceEqual(new[] { "recordatorios" }), "El presupuesto corta el lote y comienza despues de la ultima tarea");
        LiberarTiempo(); vistos.Clear(); seguir=true;
        await new EjecutorAvisosProgramados().EjecutarAsync(Autorizar(), rotacion, () => seguir);
        Ok(vistos.SequenceEqual(new[] { "whatsapp:1" }), "La siguiente llamada continua la rotacion y evita postergar un canal");
    }

    private static async Task<(int Codigo, string Texto)> Pedir(string metodo, bool seguro = true, string firma = null, byte[] cuerpo = null, string query = "")
    {
        var salida = new StringWriter(CultureInfo.InvariantCulture);
        var trabajador = new PeticionPrueba(salida, metodo, seguro, firma, cuerpo ?? Cuerpo, query);
        var contexto = new HttpContext(trabajador);
        var anterior = HttpContext.Current;
        try
        {
            HttpContext.Current = contexto;
            await new ProcesarAvisos().ProcessRequestAsync(contexto);
            contexto.Response.Flush();
            return (contexto.Response.StatusCode, salida.ToString());
        }
        finally { HttpContext.Current = anterior; }
    }
    private static async Task ProbarHttpSinSql()
    {
        Ok((await Pedir("GET")).Codigo == 405, "El punto de entrada rechaza GET");
        Ok((await Pedir("POST", false, Firma())).Codigo == 403, "El punto de entrada exige HTTPS");
        Ok((await Pedir("POST", firma: Firma(), query: "local=2")).Codigo == 400, "No admite parametros para cambiar el alcance");
        Ok((await Pedir("POST")).Codigo == 401, "Una llamada sin firma se rechaza antes de consultar SQL");
        Ok((await Pedir("POST", firma: Firma(ClaveAjena))).Codigo == 401, "Una firma ajena se rechaza antes de consultar SQL");
        Ok((await Pedir("POST", firma: Firma(), cuerpo: new byte[1025])).Codigo == 413, "El cuerpo tiene un limite pequeno");
        byte[] arbitrario = Encoding.UTF8.GetBytes("{\"destinatario\":\"nadie@example.test\"}");
        Ok((await Pedir("POST", firma: Firma(cuerpo: arbitrario), cuerpo: arbitrario)).Codigo == 400, "El cuerpo no permite elegir destinatarios");
        Environment.SetEnvironmentVariable("BARBERUP_JOB_ENABLED", "false");
        Ok((await Pedir("POST", firma: Firma())).Codigo == 404, "El programador permanece cerrado sin activacion explicita");
        Environment.SetEnvironmentVariable("BARBERUP_JOB_ENABLED", "true");
    }
    private static async Task ProbarHttpConSql()
    {
        LiberarTiempo();
        string firma = Firma();
        var valida = await Pedir("POST", firma: firma);
        Ok(valida.Codigo == 200 && valida.Texto == "OK", "Una llamada firmada completa el recorrido sin canales habilitados");
        int cantidad = (int)Escalar("SELECT COUNT(*) FROM dbo.ProgramadorAvisosFirmas;");
        var repetida = await Pedir("POST", firma: firma);
        Ok(repetida.Codigo == 200 && (int)Escalar("SELECT COUNT(*) FROM dbo.ProgramadorAvisosFirmas;") == cantidad, "Un reintento devuelve una respuesta pequena sin repetir la firma");
        Ok(!valida.Texto.Contains(ClaveActual) && !valida.Texto.Contains(Db), "La respuesta no expone claves ni la conexion");
        LiberarTiempo();
        Environment.SetEnvironmentVariable("BARBERUP_MAIL_ENABLED", "true");
        Ok((await Pedir("POST", firma: Firma())).Codigo == 200, "El modo verificar no construye transportes aunque un canal este habilitado");
        Environment.SetEnvironmentVariable("BARBERUP_MAIL_ENABLED", "false");
    }

    private static async Task ProbarIis()
    {
        string programa = Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string iisExe = Path.Combine(programa, "IIS Express", "iisexpress.exe");
        string plantilla = Path.Combine(programa, "IIS Express", "config", "templates", "PersonalWebServer", "applicationhost.config");
        string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarberUP", "Revisiones", "programador-" + Guid.NewGuid().ToString("N"));
        string sitio = Path.Combine(carpeta, "sitio");
        Directory.CreateDirectory(Path.Combine(sitio, "bin"));
        foreach (string archivo in Directory.GetFiles("Web/bin", "*.dll")) File.Copy(archivo, Path.Combine(sitio, "bin", Path.GetFileName(archivo)));
        File.Copy("Web/ProcesarAvisos.ashx", Path.Combine(sitio, "ProcesarAvisos.ashx"));
        File.WriteAllText(Path.Combine(sitio, "salud.htm"), "FIXTURE_OK");
        var configWeb = new XDocument(new XElement("configuration",
            new XElement("system.web", new XElement("compilation", new XAttribute("targetFramework", "4.8")),
                new XElement("httpRuntime", new XAttribute("targetFramework", "4.8")),
                new XElement("customErrors", new XAttribute("mode", "On"))),
            new XElement(XDocument.Load("Web/Web.config").Root.Element("runtime"))));
        configWeb.Save(Path.Combine(sitio, "Web.config"));
        var config = XDocument.Load(plantilla);
        var site = config.Root.Element("system.applicationHost").Element("sites").Element("site");
        site.SetAttributeValue("name", "PruebaProgramadorAvisos");
        site.Element("application").SetAttributeValue("applicationPool", "Clr4IntegratedAppPool");
        site.Element("application").Element("virtualDirectory").SetAttributeValue("physicalPath", sitio);
        site.Element("bindings").ReplaceNodes(new XElement("binding", new XAttribute("protocol", "https"), new XAttribute("bindingInformation", "*:44394:localhost")));
        string rutaConfig = Path.Combine(carpeta, "applicationhost.config"); config.Save(rutaConfig);
        var inicio = new ProcessStartInfo(iisExe, "/config:\"" + rutaConfig + "\" /site:PruebaProgramadorAvisos /systray:false")
        {
            UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        Process proceso = null;
        try
        {
            proceso = Process.Start(inicio);
            var salidaIis = proceso.StandardOutput.ReadToEndAsync();
            var erroresIis = proceso.StandardError.ReadToEndAsync();
            using (var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(15) })
            {
                const string raiz = "https://localhost:44394/";
                bool listo = false;
                for (int i = 0; i < 20 && !proceso.HasExited; i++)
                {
                    try { using (var r = await http.GetAsync(raiz + "salud.htm")) listo = r.IsSuccessStatusCode; }
                    catch (HttpRequestException) { }
                    if (listo) break;
                    await Task.Delay(500);
                }
                Ok(listo, "IIS Express propio inicia con HTTPS y certificado validado");
                using (var r = await http.GetAsync(raiz + "ProcesarAvisos.ashx"))
                    Ok((int)r.StatusCode == 405, "El handler publicado se carga y rechaza GET en IIS real");
                using (var r = await http.PostAsync(raiz + "ProcesarAvisos.ashx", new ByteArrayContent(Cuerpo)))
                    Ok((int)r.StatusCode == 401, "IIS real rechaza POST sin firma");
                LiberarTiempo();
                string firma = Firma();
                for (int i = 0; i < 2; i++)
                {
                    using (var pedido = new HttpRequestMessage(HttpMethod.Post, raiz + "ProcesarAvisos.ashx"))
                    {
                        pedido.Content = new ByteArrayContent(Cuerpo);
                        pedido.Headers.TryAddWithoutValidation("Upstash-Signature", firma);
                        using (var r = await http.SendAsync(pedido))
                        {
                            string texto = await r.Content.ReadAsStringAsync();
                            if ((int)r.StatusCode != 200 || texto != "OK")
                                Console.Error.WriteLine("Respuesta de fixture: HTTP " + (int)r.StatusCode + "; longitud=" + texto.Length
                                    + "; estado=" + (texto == "PROCESSING_FAILED" || texto == "NOT_CONFIGURED" || texto == "UNAUTHORIZED" ? texto : "otro"));
                            Ok((int)r.StatusCode == 200 && texto == "OK", i == 0
                                ? "IIS real verifica la firma, consulta SQL y responde sin datos privados"
                                : "El reintento real sobre HTTPS no repite el trabajo");
                            Ok(r.Headers.CacheControl != null && r.Headers.CacheControl.NoStore, "La respuesta HTTPS del programador no se almacena en cache");
                        }
                    }
                }
            }
        }
        finally
        {
            if (proceso != null)
            {
                if (!proceso.HasExited)
                { proceso.StandardInput.WriteLine("q"); if (!proceso.WaitForExit(5000)) { proceso.Kill(); proceso.WaitForExit(); } }
                proceso.Dispose();
            }
        }
    }

    private sealed class PeticionPrueba : SimpleWorkerRequest
    {
        private readonly string metodo, firma;
        private readonly bool seguro;
        private readonly byte[] cuerpo;
        public PeticionPrueba(TextWriter salida, string metodo, bool seguro, string firma, byte[] cuerpo, string query)
            : base("/", Path.GetFullPath("Web"), "ProcesarAvisos.ashx", query, salida)
        { this.metodo=metodo;this.seguro=seguro;this.firma=firma;this.cuerpo=cuerpo; }
        public override string GetHttpVerbName() => metodo;
        public override bool IsSecure() => seguro;
        public override int GetLocalPort() => seguro ? 443 : 80;
        public override bool IsClientConnected() => true;
        public override string GetServerName() => "barberup.example.test";
        public override string GetKnownRequestHeader(int indice)
        {
            if(indice==HeaderContentLength)return cuerpo.Length.ToString(CultureInfo.InvariantCulture);
            if(indice==HeaderContentType)return "application/json";
            if(indice==HeaderHost)return "barberup.example.test";
            return base.GetKnownRequestHeader(indice);
        }
        public override string GetUnknownRequestHeader(string nombre) => string.Equals(nombre,"Upstash-Signature",StringComparison.OrdinalIgnoreCase)?firma:null;
        public override string[][] GetUnknownRequestHeaders() => firma==null ? new string[0][] : new[] { new[] { "Upstash-Signature", firma } };
        public override byte[] GetPreloadedEntityBody() => cuerpo;
        public override int GetPreloadedEntityBodyLength() => cuerpo.Length;
        public override bool IsEntireEntityBodyIsPreloaded() => true;
        public override int GetTotalEntityBodyLength() => cuerpo.Length;
    }

    private sealed class TransporteCorreoProhibido : IEnviadorCorreo
    { public void Enviar(MensajeCorreo mensaje) => throw new InvalidOperationException("No debe iniciarse un transporte."); }
    private sealed class TransporteWhatsAppProhibido : IEnviadorRecordatorioWhatsApp
    {
        public int BarberiaId => 1;
        public Task<string> EnviarAsync(string destinatario,string[] valores) => throw new InvalidOperationException("No debe iniciarse un transporte.");
    }
}
