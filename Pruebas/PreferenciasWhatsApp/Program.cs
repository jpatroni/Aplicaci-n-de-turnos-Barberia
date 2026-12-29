using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Aplicación_de_turnos_Barberia.Seguridad;
using Datos;
using Dominio;

internal static class Program
{
    private static readonly string marca = Guid.NewGuid().ToString("N").Substring(0, 12);
    private static readonly string db = "BarberUP_WA_Test_" + marca;
    private static readonly List<string> comprobaciones = new List<string>();
    private static readonly PreferenciaWhatsAppDatos datos = new PreferenciaWhatsAppDatos();
    private static readonly string[] emails = Enumerable.Range(0, 4).Select(i => "whatsapp-" + i + "-" + marca + "@example.test").ToArray();
    private const string Campo = "ctl00$ContentPlaceHolder1$";
    private static string repo, cadena, clave;
    private static int usuarioA, usuarioOtroA, usuarioB, administrador;
    private static Process servidor;
    private static bool creada, correcto;

    private static int Main()
    {
        repo = Directory.GetCurrentDirectory();
        string anterior = Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        try
        {
            if (!Regex.IsMatch(db, @"\ABarberUP_WA_Test_[a-f0-9]{12}\z") || !File.Exists(Path.Combine(repo,"Web","Web.csproj")))
                throw new InvalidOperationException("Entorno de prueba inválido.");
            using (var c = new SqlConnection(Maestra())) { c.Open(); Ejecutar(c, "CREATE DATABASE [" + db + "];"); creada = true; }
            cadena = new SqlConnectionStringBuilder(Maestra()) { InitialCatalog = db }.ConnectionString;
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", cadena);
            Preparar();
            ProbarDatos();
            IniciarServidor();
            ProbarHttp().GetAwaiter().GetResult();
            correcto = true;
            Console.WriteLine("RESULTADO: " + comprobaciones.Count + " comprobaciones correctas; mensajes enviados=0.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message); return 1; }
        finally
        {
            if (servidor != null)
            {
                if (!servidor.HasExited) { servidor.StandardInput.WriteLine("q"); if (!servidor.WaitForExit(5000)) { servidor.Kill(); servidor.WaitForExit(); } }
                servidor.Dispose();
            }
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", anterior);
            bool eliminada = false;
            if (creada && Regex.IsMatch(db, @"\ABarberUP_WA_Test_[a-f0-9]{12}\z"))
            {
                SqlConnection.ClearAllPools();
                using (var c = new SqlConnection(Maestra()))
                {
                    c.Open(); Ejecutar(c, "ALTER DATABASE [" + db + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + db + "];");
                    using (var q = new SqlCommand("SELECT DB_ID(@Db)",c)) { q.Parameters.AddWithValue("@Db",db); eliminada=q.ExecuteScalar()==DBNull.Value; }
                }
            }
            File.WriteAllText(Path.Combine(repo,"Pruebas","PreferenciasWhatsApp","resultado-selector-pais.json"),
                new JavaScriptSerializer().Serialize(new { Resultado=correcto?"Correcto":"Fallido", Comprobaciones=comprobaciones,
                    BaseTemporalEliminada=eliminada, MensajesEnviados=0 }));
            Console.WriteLine("Base temporal eliminada=" + eliminada + "; solo se detuvo el IIS de esta prueba.");
        }
    }

    private static string Maestra() => "Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static void Ejecutar(SqlConnection c, string sql) { using (var q = new SqlCommand(sql,c)) q.ExecuteNonQuery(); }
    private static object Sql(string sql)
    { using (var c = new SqlConnection(cadena)) { c.Open(); using (var q = new SqlCommand(sql,c)) return q.ExecuteScalar(); } }
    private static void Ok(bool condicion, string mensaje)
    { if (!condicion) throw new InvalidOperationException("Fallo: " + mensaje); comprobaciones.Add(mensaje); Console.WriteLine("OK: " + mensaje); }
    private static void Rechaza<T>(Action accion, string mensaje) where T : Exception
    { try { accion(); } catch (T) { Ok(true,mensaje); return; } throw new InvalidOperationException("Se aceptó: " + mensaje); }

    private static void Preparar()
    {
        using (var c = new SqlConnection(cadena))
        {
            c.Open();
            string esquema = File.ReadAllText(Path.Combine(repo,"Pruebas","RegistroHttp","Esquema.sql")).Replace("BarberUP_HTTP_Test_","BarberUP_WA_Test_");
            using (var q = new SqlCommand(esquema,c)) { q.Parameters.AddWithValue("@Marca",marca); q.ExecuteNonQuery(); }
            foreach (string f in new[] { "07_Local_TurnosPorBarberia.sql", "08_Local_CuentasYClientesPorBarberia.sql", "09_Local_EnlacesDeRegistro.sql", "12_Local_PreferenciasWhatsApp.sql", "12_Local_PreferenciasWhatsApp.sql" })
                Ejecutar(c, File.ReadAllText(Path.Combine(repo,"BaseDeDatos",f)).Replace("N'BarberiaDB'","N'"+db+"'"));
        }
        using (var azar = RandomNumberGenerator.Create()) { var bytes=new byte[24]; azar.GetBytes(bytes); clave=Convert.ToBase64String(bytes); }
        string hash = Contrasenas.GenerarHash(clave);
        for (int i=0;i<3;i++)
            new RegistroDatos().RegistrarCliente(new Cliente { Nombre="Cliente ficticio "+i, Apellido="Prueba", Telefono="1111222233", Email=emails[i] },hash,i==2?2:1);
        usuarioA = new UsuarioDatos().BuscarPorEmail(emails[0]).Id;
        usuarioOtroA = new UsuarioDatos().BuscarPorEmail(emails[1]).Id;
        usuarioB = new UsuarioDatos().BuscarPorEmail(emails[2]).Id;
        using (var c = new SqlConnection(cadena))
        {
            c.Open(); using (var q = new SqlCommand("INSERT dbo.Usuarios(BarberiaId,EmailAcceso,Perfil,PasswordHash) OUTPUT INSERTED.Id VALUES(1,@Email,2,@Hash);",c))
            { q.Parameters.AddWithValue("@Email",emails[3]); q.Parameters.AddWithValue("@Hash",hash); administrador=(int)q.ExecuteScalar(); }
        }
    }

    private static void ProbarDatos()
    {
        Ok((int)Sql("SELECT COUNT(*) FROM dbo.PreferenciasWhatsAppClientes")==0,"La migración idempotente no da consentimiento a clientes existentes");
        Ok(!datos.LeerPropia(usuarioA,0,1).PermiteRecordatorios,"Una cuenta empieza sin autorización de WhatsApp");
        Ok(ReglasPreferenciaWhatsApp.NormalizarTelefono("+54 (11) 0000-0001")=="541100000001", "Se eliminan separadores sin agregar el 9 ni cambiar los dígitos");
        Ok(ReglasPreferenciaWhatsApp.NormalizarTelefono("+54 9 11 0000 0001")=="5491100000001", "El 9 se conserva si la persona lo ingresó");
        Ok(ReglasPreferenciaWhatsApp.UnirTelefono("54","11 0000-0001")=="541100000001", "Argentina une el prefijo elegido al número nacional sin agregar un 9");
        Ok(ReglasPreferenciaWhatsApp.UnirTelefono("54","9 11 0000 0001")=="5491100000001", "Un número argentino existente conserva el 9 móvil explícito");
        Ok(ReglasPreferenciaWhatsApp.UnirTelefono("39","06 0000 0001")=="390600000001", "El cero nacional significativo de Italia se conserva");
        Ok(ReglasPreferenciaWhatsApp.UnirTelefono("598","99000001")=="59899000001", "Otro país se combina con su propio prefijo");
        foreach (string nacional in new[] {"01100000001", "541100000001", "+541100000001", "111500000001", "11\n00000001", "１１０００００００１"})
            Rechaza<ArgumentException>(()=>ReglasPreferenciaWhatsApp.UnirTelefono("54",nacional), "Argentina rechaza troncal, prefijo repetido o formato inválido (caso "+comprobaciones.Count+")");
        Rechaza<ArgumentException>(()=>ReglasPreferenciaWhatsApp.UnirTelefono("999","1100000001"),"Un prefijo inexistente se rechaza en el servidor");
        Rechaza<ArgumentException>(()=>ReglasPreferenciaWhatsApp.UnirTelefono("1","12120000001"),"El prefijo compartido +1 tampoco se duplica en el número nacional");
        Ok(CodigosTelefonicosPais.Separar("541100000001",out var prefijo,out var nacionalGuardado)
            && prefijo=="54" && nacionalGuardado=="1100000001", "Un número anterior de Argentina se separa sin modificar sus dígitos");
        Ok(CodigosTelefonicosPais.Separar("5491100000001",out prefijo,out nacionalGuardado)
            && prefijo=="54" && nacionalGuardado=="91100000001", "Separar un número anterior no quita el 9 argentino");
        Ok(CodigosTelefonicosPais.Separar("358400000001",out prefijo,out nacionalGuardado)
            && prefijo=="358" && nacionalGuardado=="400000001", "La separación elige el prefijo completo más específico");
        Ok(CodigosTelefonicosPais.Todos.Count(p=>p.Prefijo=="1")==1
            && CodigosTelefonicosPais.Todos.Single(p=>p.Prefijo=="1").Nombre.Contains("Canadá"), "Los países con +1 comparten una opción sin ambigüedad al recargar");
        foreach (string telefono in new[] { "", "123", "01234567", "1234567890123456", "５４１１０００００００１", "+5411\n00000001", "54+1100000001" })
            Rechaza<ArgumentException>(()=>datos.GuardarPropia(usuarioA,0,1,telefono,true),"Teléfono inválido rechazado sin persistir (caso "+comprobaciones.Count+")");
        Ok((int)Sql("SELECT COUNT(*) FROM dbo.PreferenciasWhatsAppClientes")==0,"Las entradas inválidas no crean preferencias");
        Rechaza<UnauthorizedAccessException>(()=>datos.GuardarPropia(usuarioA,0,2,"541100000001",true),"Datos rechaza una cuenta de otra barbería");
        Rechaza<UnauthorizedAccessException>(()=>datos.GuardarPropia(administrador,0,1,"541100000001",true),"Administración no puede dar consentimiento en nombre de un cliente");
        Rechaza<UnauthorizedAccessException>(()=>datos.GuardarPropia(usuarioA,1,1,"541100000001",true),"Datos vuelve a verificar la versión de credenciales");
        Ok(datos.LeerPropia(usuarioA,0,2)==null && datos.LeerPropia(administrador,0,1)==null,"Las lecturas ajenas o de personal no revelan preferencias");
        Task.WaitAll(Task.Run(()=>datos.GuardarPropia(usuarioA,0,1,"541100000001",true)),Task.Run(()=>datos.GuardarPropia(usuarioA,0,1,"541100000001",true)));
        Ok((int)Sql("SELECT COUNT(*) FROM dbo.PreferenciasWhatsAppClientes")==1,"Dos altas simultáneas conservan una sola preferencia");
        var previo=datos.LeerPropia(usuarioA,0,1);
        datos.GuardarPropia(usuarioA,0,1,"541100000001",true);
        Ok(previo.ConsentimientoUtc==datos.LeerPropia(usuarioA,0,1).ConsentimientoUtc,"Guardar sin cambios conserva la fecha del consentimiento");
        datos.GuardarPropia(usuarioA,0,1,"541100000002",true);
        var cambiado=datos.LeerPropia(usuarioA,0,1);
        Ok(cambiado.Telefono=="541100000002" && cambiado.ConsentimientoUtc>=previo.ConsentimientoUtc,"Cambiar el número registra la autorización para ese destino");
        datos.GuardarPropia(usuarioA,0,1,"número inválido",false);
        var baja=datos.LeerPropia(usuarioA,0,1);
        Ok(!baja.PermiteRecordatorios && baja.Telefono=="" && baja.RetiradoUtc.HasValue,"Retirar el permiso es posible sin un teléfono válido y elimina ese destino");
        Ok(baja.ConsentimientoUtc.HasValue && baja.ConsentimientoUtc.Value.Kind==DateTimeKind.Utc,"El consentimiento conserva su fecha UTC y la baja queda registrada");
        Rechaza<SqlException>(()=>Sql("INSERT dbo.PreferenciasWhatsAppClientes(BarberiaId,ClienteId,UsuarioId,Telefono,PermiteRecordatorios,VersionConsentimiento,ConsentimientoUtc,ActualizadaUtc) SELECT 2,ClienteId,"+usuarioB+",'541100000003',1,'prueba',SYSUTCDATETIME(),SYSUTCDATETIME() FROM dbo.Usuarios WHERE Id="+usuarioA),"SQL rechaza una ficha asociada a otra barbería");
    }

    private static void IniciarServidor()
    {
        var inicio = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"IIS Express","iisexpress.exe"),
            "/path:\""+Path.Combine(repo,"Web")+"\" /port:53625 /systray:false /clr:v4.0")
        { UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true };
        inicio.EnvironmentVariables["BARBERUP_DB_CONNECTION"]=cadena;
        inicio.EnvironmentVariables["BARBERUP_MAIL_ENABLED"]="false";
        servidor=Process.Start(inicio);
        servidor.OutputDataReceived+=(_,e)=>{}; servidor.ErrorDataReceived+=(_,e)=>{}; servidor.BeginOutputReadLine(); servidor.BeginErrorReadLine();
    }

    private sealed class Pagina { public int Codigo; public string Ruta,Html; public bool SinCache; }
    private static HttpClient ClienteHttp() => new HttpClient(new HttpClientHandler { CookieContainer=new CookieContainer(),AllowAutoRedirect=true,MaxAutomaticRedirections=8 })
        { BaseAddress=new Uri("http://localhost:53625"),Timeout=TimeSpan.FromSeconds(60) };
    private static async Task<Pagina> Leer(HttpResponseMessage respuesta)
    { using(respuesta) return new Pagina { Codigo=(int)respuesta.StatusCode,Ruta=respuesta.RequestMessage.RequestUri.AbsolutePath,Html=await respuesta.Content.ReadAsStringAsync(),SinCache=respuesta.Headers.CacheControl!=null && respuesta.Headers.CacheControl.NoStore }; }
    private static async Task<Pagina> Get(HttpClient cliente,string ruta) => await Leer(await cliente.GetAsync(ruta));
    private static async Task<Pagina> Post(HttpClient cliente,string ruta,Dictionary<string,string> valores)
    { using(var cuerpo=new FormUrlEncodedContent(valores)) return await Leer(await cliente.PostAsync(ruta,cuerpo)); }
    private static Dictionary<string,string> Campos(string html)
    {
        var campos=new Dictionary<string,string>();
        foreach(Match input in Regex.Matches(html,"<input\\b[^>]*>",RegexOptions.IgnoreCase))
        {
            var atributos=Regex.Matches(input.Value,"(?<n>[\\w:-]+)\\s*=\\s*[\"'](?<v>[^\"']*)[\"']").Cast<Match>()
                .ToDictionary(m=>m.Groups["n"].Value,m=>WebUtility.HtmlDecode(m.Groups["v"].Value),StringComparer.OrdinalIgnoreCase);
            if(atributos.TryGetValue("type",out var tipo) && tipo.Equals("hidden",StringComparison.OrdinalIgnoreCase) && atributos.TryGetValue("name",out var nombre))
                campos[nombre]=atributos.TryGetValue("value",out var valor)?valor:"";
        }
        if(!campos.ContainsKey("__VIEWSTATE")) throw new InvalidOperationException("No se recibió el formulario de prueba.");
        return campos;
    }
    private static Dictionary<string,string> DatosAvisos(string html,string telefono,bool permite,string prefijo="54")
    {
        var campos=Campos(html); campos[Campo+"txtWhatsApp"]=telefono; campos[Campo+"ddlPaisWhatsApp"]=prefijo; campos[Campo+"btnGuardarAvisos"]="Guardar preferencias";
        if(permite) campos[Campo+"chkPermitirWhatsApp"]="on";
        return campos;
    }
    private static async Task Ingresar(HttpClient cliente,string email)
    {
        Pagina formulario=null;
        for(int i=0;i<30;i++)
        {
            try { formulario=await Get(cliente,"/Ingresar.aspx"); break; }
            catch(HttpRequestException) { if(servidor.HasExited) throw; await Task.Delay(200); }
        }
        if(formulario==null || formulario.Codigo!=200) throw new InvalidOperationException("No respondió la aplicación aislada.");
        var campos=Campos(formulario.Html); campos[Campo+"txtEmail"]=email; campos[Campo+"txtPassword"]=clave; campos[Campo+"btnIngresar"]="Ingresar";
        var respuesta=await Post(cliente,"/Ingresar.aspx",campos);
        if(respuesta.Codigo!=200)
        {
            string diagnostico=Regex.Match(WebUtility.HtmlDecode(respuesta.Html),@"CS\d{4}[^\r\n<]{0,180}").Value;
            throw new InvalidOperationException("Ingreso aislado: HTTP "+respuesta.Codigo+" en "+respuesta.Ruta+". "+diagnostico);
        }
        Ok(respuesta.Codigo==200 && !respuesta.Ruta.EndsWith("Ingresar.aspx",StringComparison.OrdinalIgnoreCase)
            && respuesta.Html.Contains(marca),"Ingreso por HTTP con la cuenta ficticia esperada");
    }

    private static async Task ProbarHttp()
    {
        string rutaA="/b/http-a-"+marca+"/avisos", rutaB="/b/http-b-"+marca+"/avisos";
        using(var publico=ClienteHttp())
        {
            await Ingresar(publico,emails[0]);
        }
        using var anonimo=ClienteHttp();
        var sinSesion=await Get(anonimo,rutaA);
        string errorPagina=Regex.Match(WebUtility.HtmlDecode(sinSesion.Html),@"CS\d{4}[^\r\n<]{0,180}").Value;
        Ok(sinSesion.Codigo==200 && (sinSesion.Ruta.EndsWith("/ingresar") || sinSesion.Ruta.EndsWith("/Ingresar.aspx")),
            "Una persona sin sesión debe ingresar antes de ver preferencias (HTTP "+sinSesion.Codigo+", "+sinSesion.Ruta+", "+errorPagina+")");
        using var a=ClienteHttp(); using var b=ClienteHttp(); using var otroA=ClienteHttp(); using var admin=ClienteHttp();
        await Ingresar(a,emails[0]); await Ingresar(b,emails[2]); await Ingresar(otroA,emails[1]); await Ingresar(admin,emails[3]);
        var formularioA=await Get(a,rutaA);
        Ok(formularioA.Codigo==200 && formularioA.SinCache && formularioA.Html.Contains("HTTP A "+marca),"El formulario autenticado corresponde al local y no se guarda en caché");
        Ok(!Regex.IsMatch(formularioA.Html,"<input[^>]*chkPermitirWhatsApp[^>]*checked",RegexOptions.IgnoreCase),"El formulario no activa la autorización por defecto");
        Ok(Regex.IsMatch(formularioA.Html,"<option[^>]*selected=\"selected\"[^>]*value=\"54\"|<option[^>]*value=\"54\"[^>]*selected=\"selected\"")
            && formularioA.Html.Contains("tel-national"), "El cliente nuevo recibe Argentina seleccionada y un campo de número nacional");
        Ok((await Get(a,rutaB)).Codigo==403,"Una sesión de A no abre las preferencias del local B");
        Ok((await Get(admin,rutaA)).Codigo==403,"Administración no accede a la pantalla de consentimiento del cliente");
        var forjados=DatosAvisos(formularioA.Html,"(11) 0000-0011",true);
        forjados["UsuarioId"]=usuarioB.ToString(); forjados["BarberiaId"]="2"; forjados["ClienteId"]="999999";
        var guardado=await Post(a,rutaA+"?UsuarioId="+usuarioB+"&BarberiaId=2&ClienteId=999999",forjados);
        Ok(guardado.Codigo==200 && guardado.Html.Contains("Tus preferencias quedaron guardadas."),"El formulario guarda usando la identidad de sesión e ignora IDs manipulados");
        Ok(datos.LeerPropia(usuarioA,0,1).Telefono=="541100000011" && !datos.LeerPropia(usuarioB,0,2).PermiteRecordatorios && !datos.LeerPropia(usuarioOtroA,0,1).PermiteRecordatorios,
            "Los cambios de A no afectan a otro cliente del mismo local ni a B");
        Ok(guardado.Html.Contains("value=\"1100000011\"") && !guardado.Html.Contains("value=\"541100000011\""), "El formulario recarga el número guardado sin duplicar el país");
        var formularioB=await Get(b,rutaB);
        Ok(!formularioB.Html.Contains("1100000011") && !formularioB.Html.Contains("HTTP A "+marca),"El cliente B no recibe datos ni teléfonos del local A");
        var guardadoB=await Post(b,rutaB,DatosAvisos(formularioB.Html,"99000022",true,"598"));
        Ok(datos.LeerPropia(usuarioB,0,2).Telefono=="59899000022" && datos.LeerPropia(usuarioA,0,1).Telefono=="541100000011", "Ambas barberías conservan su propio consentimiento, país y número");
        Ok(Regex.IsMatch(guardadoB.Html,"<option[^>]*selected=\"selected\"[^>]*value=\"598\"|<option[^>]*value=\"598\"[^>]*selected=\"selected\"")
            && guardadoB.Html.Contains("value=\"99000022\""), "Elegir Uruguay conserva su país y número al guardar");
        var prefijoForjado=await Post(a,rutaA,DatosAvisos((await Get(a,rutaA)).Html,"1100000011",true,"999"));
        Ok((prefijoForjado.Codigo==400 || prefijoForjado.Codigo==500) && datos.LeerPropia(usuarioA,0,1).Telefono=="541100000011", "Un país manipulado fuera de la lista no cambia el destino");
        foreach (string numeroInvalido in new[] {"01100000011","541100000011"})
        {
            var rechazo=await Post(a,rutaA,DatosAvisos((await Get(a,rutaA)).Html,numeroInvalido,true));
            Ok(rechazo.Codigo==200 && !rechazo.Html.Contains("Tus preferencias quedaron guardadas.") && datos.LeerPropia(usuarioA,0,1).Telefono=="541100000011", "HTTP rechaza el cero inicial o el país repetido sin modificar preferencias");
        }
        var copia=DatosAvisos((await Get(a,rutaA)).Html,"1100000033",true);
        var cruzado=await Post(otroA,rutaA,copia);
        Ok((cruzado.Codigo==400 || cruzado.Codigo==500) && !datos.LeerPropia(usuarioOtroA,0,1).PermiteRecordatorios,"Un formulario de otro cliente del mismo local no puede reutilizarse");
        var sinToken=DatosAvisos((await Get(a,rutaA)).Html,"1100000044",true); sinToken.Remove(Campo+"hfTokenAvisos");
        Ok((await Post(a,rutaA,sinToken)).Codigo==400 && datos.LeerPropia(usuarioA,0,1).Telefono=="541100000011", "Un POST sin token del formulario no modifica el destinatario");
        var invalido=await Post(a,rutaA,DatosAvisos((await Get(a,rutaA)).Html,"123",true));
        Ok(invalido.Codigo==200 && datos.LeerPropia(usuarioA,0,1).Telefono=="541100000011", "La validación del servidor impide reemplazar el teléfono por una entrada inválida");
        var retirado=await Post(a,rutaA,DatosAvisos((await Get(a,rutaA)).Html,"dato incorrecto",false));
        Ok(retirado.Codigo==200 && !datos.LeerPropia(usuarioA,0,1).PermiteRecordatorios && datos.LeerPropia(usuarioA,0,1).Telefono=="", "El cliente puede retirar el permiso desde la web");
        Ok(datos.LeerPropia(usuarioB,0,2).PermiteRecordatorios,"Retirar el permiso en A no lo retira en B");
        string telefonoContacto=(string)Sql("SELECT c.Telefono FROM dbo.Clientes c INNER JOIN dbo.Usuarios u ON u.ClienteId=c.Id WHERE u.Id="+usuarioA);
        Ok(telefonoContacto=="1111222233" && (int)Sql("SELECT COUNT(*) FROM dbo.Turnos")==0,"La preferencia no cambia el teléfono de contacto ni crea reservas");
        Sql("UPDATE dbo.Usuarios SET VersionCredenciales=VersionCredenciales+1 WHERE Id="+usuarioA);
        Ok((await Get(a,rutaA)).Codigo==403 && datos.LeerPropia(usuarioA,0,1)==null,"Una sesión revocada pierde acceso a las preferencias");
        Sql("UPDATE dbo.Clientes SET Activo=0 WHERE Id=(SELECT ClienteId FROM dbo.Usuarios WHERE Id="+usuarioB+")");
        Rechaza<UnauthorizedAccessException>(()=>datos.GuardarPropia(usuarioB,0,2,"541100000055",true),"Una ficha dada de baja no puede cambiar su autorización");
    }
}
