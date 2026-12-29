using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using Datos;
using Dominio;
using Notificaciones;
using Aplicación_de_turnos_Barberia.Seguridad;

internal static class Program
{
    private static readonly string marca = Guid.NewGuid().ToString("N").Substring(0,12);
    private static readonly string db = "BarberUP_Rec_Test_" + marca;
    private const string origen = "http://localhost:53623";
    private const string prefijo = "ctl00$ContentPlaceHolder1$";
    private static string cadena, clave, nueva, hash, repo;
    private static int managerId, localA, localB;
    private static string manager, adminA, adminB, recepcionA, clienteA;
    private static ConfiguracionCorreo config;
    private static Process iis;
    private static bool creada, completo;
    private static readonly List<string> comprobaciones = new List<string>();
    private static readonly Dictionary<string,string> anteriores = new Dictionary<string,string>();
    private static readonly Capturador buzón = new Capturador();
    private static int Main()
    {
        repo=Directory.GetCurrentDirectory();
        try
        {
            if(!File.Exists(Path.Combine(repo,"Web","Web.csproj")) || !Regex.IsMatch(db,@"\ABarberUP_Rec_Test_[a-f0-9]{12}\z")) throw new InvalidOperationException("Entorno inválido.");
            clave=Convert.ToBase64String(CriptografiaRecuperacion.Nonce()); nueva=Convert.ToBase64String(CriptografiaRecuperacion.Nonce());
            hash=Contrasenas.GenerarHash(clave);
            manager="manager-"+marca+"@example.test"; adminA="admin-a-"+marca+"@example.test";
            adminB="admin-b-"+marca+"@example.test"; recepcionA="recepcion-"+marca+"@example.test";clienteA="cliente-"+marca+"@example.test";
            using(var c=new SqlConnection(Maestra())) { c.Open(); Ejecutar(c,"CREATE DATABASE ["+db+"];");creada=true; }
            cadena=new SqlConnectionStringBuilder(Maestra()){InitialCatalog=db}.ConnectionString;
            Variable("BARBERUP_DB_CONNECTION",cadena);
            foreach(var v in new Dictionary<string,string>{{"BARBERUP_MAIL_ENABLED","true"},{"BARBERUP_MAIL_FROM","noreply@example.test"},
                {"BARBERUP_MAIL_HOST","smtp.example.test"},{"BARBERUP_MAIL_PORT","465"},{"BARBERUP_MAIL_PASSWORD","simulada"},
                {"BARBERUP_PUBLIC_URL",origen+"/"},{"BARBERUP_MAIL_IMMEDIATE","false"},{"BARBERUP_RESET_KEY",Convert.ToBase64String(CriptografiaRecuperacion.Nonce())}}) Variable(v.Key,v.Value);
            config=ConfiguracionCorreo.Cargar(); Preparar(); managerId=new InicializacionTotalManager().CrearPrimero(manager,hash);
            IniciarServidor(); FlujoHttp().GetAwaiter().GetResult(); CasosDatos(); EnvioAlMomento().GetAwaiter().GetResult();
            completo=true; Console.WriteLine("Resultado=Correcto; comprobaciones="+comprobaciones.Count); return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message);return 1; }
        finally
        {
            DetenerServidor();
            foreach(var v in anteriores) Environment.SetEnvironmentVariable(v.Key,v.Value);
            bool eliminada=false;
            if(creada)
            {
                SqlConnection.ClearAllPools(); using(var c=new SqlConnection(Maestra()))
                {c.Open(); Ejecutar(c,"ALTER DATABASE ["+db+"] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ["+db+"];");
                    using(var q=new SqlCommand("SELECT DB_ID(@Nombre)",c)){q.Parameters.AddWithValue("@Nombre",db);eliminada=q.ExecuteScalar()==DBNull.Value;}}
            }
            File.WriteAllText(Path.Combine(repo,"Pruebas","RecuperacionHttp","resultado-2026-12-15.json"),
                new JavaScriptSerializer().Serialize(new{Resultado=completo?"Correcto":"Fallido",Comprobaciones=comprobaciones,BaseTemporalEliminada=eliminada,ServidorTemporalDetenido=true,CorreosRealesEnviados=0}),new UTF8Encoding(true));
            Console.WriteLine("Base temporal eliminada="+eliminada+"; correos reales enviados=0");
        }
    }
    private static void Variable(string n,string v){anteriores[n]=Environment.GetEnvironmentVariable(n);Environment.SetEnvironmentVariable(n,v);}
    private static string Maestra()=>"Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static void Ejecutar(SqlConnection c,string sql){using(var q=new SqlCommand(sql,c))q.ExecuteNonQuery();}
    private static object Escalar(string sql){using(var c=new SqlConnection(cadena)){c.Open();using(var q=new SqlCommand(sql,c))return q.ExecuteScalar();}}
    private static void Sql(string sql){using(var c=new SqlConnection(cadena)){c.Open();Ejecutar(c,sql);}}
    private static void Ok(bool v,string nombre){if(!v)throw new InvalidOperationException("Fallo: "+nombre);comprobaciones.Add(nombre);Console.WriteLine("OK: "+nombre);}
    private static void Niega(Action a,string nombre){try{a();}catch(UnauthorizedAccessException){Ok(true,nombre);return;}throw new InvalidOperationException("Se aceptó: "+nombre);}
    private static void Preparar()
    {
        using(var c=new SqlConnection(cadena))
        {
            c.Open(); string s=File.ReadAllText(Path.Combine(repo,"Pruebas","RegistroHttp","Esquema.sql")).Replace("BarberUP_HTTP_Test_","BarberUP_Rec_Test_");
            using(var q=new SqlCommand(s,c)){q.Parameters.AddWithValue("@Marca",marca);q.ExecuteNonQuery();}
            foreach(string f in new[]{"07_Local_TurnosPorBarberia.sql","08_Local_CuentasYClientesPorBarberia.sql","09_Local_EnlacesDeRegistro.sql","10_Local_RecuperacionContrasenas.sql"})
                Ejecutar(c,File.ReadAllText(Path.Combine(repo,"BaseDeDatos",f)).Replace("N'BarberiaDB'","N'"+db+"'"));
        }
    }
    private static void DetenerServidor()
    { if(iis==null)return; if(!iis.HasExited){iis.StandardInput.WriteLine("q");if(!iis.WaitForExit(5000)){iis.Kill();iis.WaitForExit();}}iis.Dispose();iis=null; }
    private static void IniciarServidor()
    {
        var p=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"IIS Express","iisexpress.exe"),
            "/path:\""+Path.Combine(repo,"Web")+"\" /port:53623 /systray:false /clr:v4.0")
            {UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
        iis=Process.Start(p);iis.OutputDataReceived+=(_,e)=>{};iis.ErrorDataReceived+=(_,e)=>{};iis.BeginOutputReadLine();iis.BeginErrorReadLine();
    }
    private sealed class Pagina{public int Codigo;public string Ruta,Html;public bool SinCache;public string Referrer;}
    private static HttpClient Cliente()=>new HttpClient(new HttpClientHandler{CookieContainer=new CookieContainer(),AllowAutoRedirect=true}){BaseAddress=new Uri(origen),Timeout=TimeSpan.FromSeconds(60)};
    private static async Task<Pagina> Leer(HttpResponseMessage r){using(r)return new Pagina{Codigo=(int)r.StatusCode,Ruta=r.RequestMessage.RequestUri.AbsolutePath,Html=WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()),SinCache=r.Headers.CacheControl?.NoStore==true,Referrer=r.Headers.Contains("Referrer-Policy")?r.Headers.GetValues("Referrer-Policy").Single():""};}
    private static async Task<Pagina> Get(HttpClient c,string ruta)=>await Leer(await c.GetAsync(ruta));
    private static async Task<Pagina> Post(HttpClient c,string ruta,Dictionary<string,string>d){using(var body=new FormUrlEncodedContent(d))return await Leer(await c.PostAsync(ruta,body));}
    private static Dictionary<string,string> Campos(string html)
    {
        var d=new Dictionary<string,string>();foreach(Match m in Regex.Matches(html,"<input\\b[^>]*>",RegexOptions.IgnoreCase))
        {
            var a=Regex.Matches(m.Value,"(?<n>[\\w:-]+)\\s*=\\s*[\"'](?<v>[^\"']*)[\"']").Cast<Match>().ToDictionary(x=>x.Groups["n"].Value,x=>WebUtility.HtmlDecode(x.Groups["v"].Value),StringComparer.OrdinalIgnoreCase);
            if(a.ContainsKey("type")&&a["type"]=="hidden"&&a.ContainsKey("name"))d[a["name"]]=a.ContainsKey("value")?a["value"]:"";
        }
        if(!d.ContainsKey("__VIEWSTATE"))throw new InvalidOperationException("No hay formulario WebForms.");return d;
    }
    private static async Task<Pagina> Login(HttpClient c,string correo,string password=null)
    {var p=await Get(c,"/Ingresar.aspx");var d=Campos(p.Html);d[prefijo+"txtEmail"]=correo;d[prefijo+"txtPassword"]=password??clave;d[prefijo+"btnIngresar"]="Ingresar";return await Post(c,"/Ingresar.aspx",d);}
    private static async Task CrearLocal(HttpClient c,string slug,string admin,string recepcion="")
    {
        var d=Campos((await Get(c,"/TotalManager.aspx")).Html);
        foreach(var v in new Dictionary<string,string>{{"txtNombre",slug},{"txtSlug",slug},{"txtEmailAdmin",admin},{"txtClaveAdmin",clave},{"txtConfirmarAdmin",clave},
            {"txtEmailRecepcion",recepcion},{"txtClaveRecepcion",recepcion.Length==0?"":clave},{"txtConfirmarRecepcion",recepcion.Length==0?"":clave},{"btnCrear","Crear local y accesos"}})d[v.Key]=v.Value;
        var p=await Post(c,"/TotalManager.aspx",d);Ok(p.Codigo==200&&p.Html.Contains("La barbería y sus accesos ya están creados"),"Alta HTTP normal del local "+(recepcion.Length>0?"A":"B"));
    }
    private static async Task<Pagina> Solicitar(HttpClient c,string ruta,string correo)
    {var p=await Get(c,ruta);var d=Campos(p.Html);d["txtEmail"]=correo;d["btnSolicitar"]="Enviar enlace";return await Post(c,ruta,d);}
    private static string Mensaje(Pagina p)=>Regex.Match(p.Html,"<span id=\"lblMensaje\"[^>]*>(.*?)</span>",RegexOptions.Singleline).Groups[1].Value;
    private static int Procesar(DateTime? hora=null,IEnviadorCorreo enviador=null)=>new ProcesadorCorreos(config,enviador??buzón,reloj:()=>hora??DateTime.UtcNow).Procesar(20);
    private static Uri Enlace(string correo)=>new Uri(Regex.Match(buzón.Mensajes.Last(m=>m.Para==correo&&m.Texto.Contains("#token=")).Texto,@"http[^\s]+#token=[A-Za-z0-9_-]{43}").Value);
    private static string Token(Uri url)=>url.Fragment.Substring("#token=".Length);
    private static Guid Ref(Uri url)=>Guid.ParseExact(HttpUtility.ParseQueryString(url.Query)["solicitud"],"N");
    private static async Task<Pagina> Cambiar(HttpClient c,Uri url,string token,string password,string confirmar=null)
    {var p=await Get(c,url.PathAndQuery);var d=Campos(p.Html);d["hfToken"]=token;d["txtClave"]=password;d["txtConfirmar"]=confirmar??password;d["btnRestablecer"]="Guardar nueva contraseña";return await Post(c,url.PathAndQuery,d);}
    private static async Task FlujoHttp()
    {
        using(var m=Cliente())using(var a=Cliente())using(var b=Cliente())using(var anon=Cliente())
        {
            Pagina inicio=null;for(int i=0;i<20;i++){try{inicio=await Get(anon,"/Ingresar.aspx");break;}catch(HttpRequestException){await Task.Delay(300);}}
            Ok(inicio!=null&&inicio.Codigo==200,"Servidor temporal responde sin modificar IIS del usuario");
            Ok((await Login(m,manager)).Ruta=="/TotalManager.aspx","Inicializador y login normal habilitan TotalManager");
            await CrearLocal(m,"rec-a-"+marca,adminA,recepcionA);await CrearLocal(m,"rec-b-"+marca,adminB);
            localA=new UsuarioDatos().BuscarPorEmail(adminA).BarberiaId.Value;localB=new UsuarioDatos().BuscarPorEmail(adminB).BarberiaId.Value;
            new RegistroDatos().RegistrarCliente(new Cliente{Nombre="Recuperación",Apellido="A",Email=clienteA,Telefono="1111222233"},hash,localA);
            await Login(a,adminA);await Login(b,adminB);
            string ruta="/b/rec-a-"+marca+"/recuperar";
            var desconocido=await Solicitar(anon,ruta,"ausente@example.test");var ajeno=await Solicitar(anon,ruta,adminB);
            Ok(desconocido.Codigo==200&&Mensaje(ajeno)==Mensaje(desconocido)&&Mensaje(ajeno).Contains("Si el correo corresponde"),"Correo desconocido y correo de otro local reciben la misma respuesta");
            Ok((int)Escalar("SELECT COUNT(*) FROM dbo.RecuperacionesContrasena")==0,"El enlace A no genera recuperación para una cuenta de B");
            Ok((await Get(anon,"/b/no-existe/recuperar")).Codigo==404,"Un enlace de local inexistente no permite solicitudes");
            var pedido=await Solicitar(anon,ruta,adminA);
            Ok(pedido.Codigo==200&&Mensaje(pedido)==Mensaje(desconocido)&&pedido.SinCache&&pedido.Referrer=="no-referrer","La solicitud existente conserva respuesta genérica y no se almacena en caché");
            await Solicitar(anon,ruta,adminA);
            Ok((int)Escalar("SELECT COUNT(*) FROM dbo.RecuperacionesContrasena")==1,"La espera entre solicitudes evita correos repetidos");
            Ok(Procesar()==1&&buzón.Mensajes.Count==1&&buzón.Mensajes[0].Para==adminA,"El procesador simulado envía solo al correo registrado");
            Uri url=Enlace(adminA);
            Ok(url.Host=="localhost"&&!url.Query.Contains("token")&&Token(url).Length==43,"El enlace usa la URL configurada y deja el secreto fuera del query HTTP");
            using(var r=Cliente())
            {
                var p=await Get(r,url.PathAndQuery);
                Ok(p.Codigo==200&&p.SinCache&&p.Referrer=="no-referrer"&&!p.Html.Contains(Token(url)),"La apertura no consume ni devuelve el token del correo");
                p=await Cambiar(r,url,new string('A',43),nueva);Ok(p.Html.Contains("El enlace venció")&&new UsuarioDatos().BuscarPorEmail(adminA).VersionCredenciales==0,"Un secreto inválido no cambia la contraseña");
                p=await Cambiar(r,url,Token(url),nueva,"distinta");Ok(p.Html.Contains("no coinciden")&&new ServicioRecuperacion(config).EsValida(Ref(url),Token(url),DateTime.UtcNow),"Una confirmación incorrecta no consume el enlace");
                using(var otro=Cliente())
                {
                    var d=Campos((await Get(r,url.PathAndQuery)).Html);d["hfToken"]=Token(url);d["txtClave"]=nueva;d["txtConfirmar"]=nueva;d["btnRestablecer"]="Guardar nueva contraseña";
                    p=await Post(otro,url.PathAndQuery,d);Ok(p.Codigo==400||p.Codigo==500,"El formulario no puede reutilizarse desde otra sesión");
                }
                p=await Cambiar(r,url,Token(url),nueva);Ok(p.Html.Contains("Tu contraseña ya está actualizada")&&new UsuarioDatos().BuscarPorEmail(adminA).VersionCredenciales==1,"El cambio HTTP guarda el hash y avanza la versión");
                p=await Cambiar(r,url,Token(url),nueva);Ok(p.Html.Contains("El enlace venció"),"Un enlace consumido no se reutiliza");
            }
            Ok((await Get(a,"/Administracion.aspx")).Codigo==403,"La contraseña nueva revoca la sesión Web anterior");
            Ok((await Get(b,"/Administracion.aspx")).Codigo==200,"La sesión de la otra barbería conserva su acceso");
            Ok((await Login(a,adminA)).Ruta.EndsWith("/Ingresar.aspx")&&(await Login(a,adminA,nueva)).Ruta.EndsWith("/Administracion.aspx"),"La contraseña anterior falla y la nueva permite ingresar");
            Ok(Procesar()==1&&!buzón.Mensajes.Last().Texto.Contains("#token=")&&buzón.Mensajes.Last().Asunto.Contains("actualizada"),"El aviso de cambio no contiene un enlace de recuperación");
            var panel=await Get(m,"/TotalManager.aspx");
            string fila=Regex.Matches(panel.Html,"<div class=\"tm-cuenta-equipo\">.*?</div>",RegexOptions.Singleline).Cast<Match>().Single(x=>x.Value.Contains(recepcionA)).Value;
            string nombre=Regex.Match(fila,"name=\"([^\"]*btnRestablecerCuenta)\"").Groups[1].Value;
            var campos=Campos(panel.Html);campos[nombre]="Enviar restablecimiento";
            var accion=await Post(m,"/TotalManager.aspx",campos);
            Ok(nombre.Length>0&&accion.Codigo==200&&accion.Html.Contains("recibirá un enlace")&&Procesar()==1&&buzón.Mensajes.Last().Para==recepcionA,"El botón anidado de TotalManager envía la recuperación de la cuenta elegida");
            Ok((await Get(b,"/TotalManager.aspx")).Codigo==403,"El administrador local no obtiene el botón global");
        }
    }
    // smtp.example.test no existe: el intento fallido demuestra que la web no esperó al programador.
    private static async Task EnvioAlMomento()
    {
        DetenerServidor();Environment.SetEnvironmentVariable("BARBERUP_MAIL_IMMEDIATE","true");IniciarServidor();
        Sql("UPDATE r SET CreadaUtc=DATEADD(HOUR,-1,r.CreadaUtc) FROM dbo.RecuperacionesContrasena r WHERE r.EmailRegistrado=N'"+recepcionA+"'; DELETE dbo.IntentosRecuperacion;");
        string ruta="/b/rec-a-"+marca+"/recuperar";
        string pendiente="SELECT COUNT(*) FROM dbo.CorreosRecuperacion c JOIN dbo.RecuperacionesContrasena r ON r.Id=c.RecuperacionId WHERE r.EmailRegistrado=N'"+recepcionA+"' AND c.Tipo=1 AND c.Estado=0 AND c.Intentos=1 AND c.UltimoError IS NOT NULL";
        using(var c=Cliente())
        {
            Pagina ausente=null;for(int i=0;i<20;i++){try{ausente=await Solicitar(c,ruta,"ausente@example.test");break;}catch(HttpRequestException){await Task.Delay(300);}}
            var propia=await Solicitar(c,ruta,recepcionA);
            Ok(ausente!=null&&propia.Codigo==200&&Mensaje(propia).Length>0&&Mensaje(propia)==Mensaje(ausente),"Con envío al momento, la respuesta sigue sin revelar si la cuenta existe");
        }
        bool intentado=false;for(int i=0;i<60&&!intentado;i++){intentado=(int)Escalar(pendiente)==1;if(!intentado)await Task.Delay(250);}
        Ok(intentado,"La web intenta el envío al momento y un fallo queda pendiente una sola vez para el programador");
    }
    private static void CasosDatos()
    {
        var servicio=new ServicioRecuperacion(config);var datos=new RecuperacionContrasenaDatos();DateTime hora=DateTime.UtcNow.AddMinutes(3);
        int adminId=new UsuarioDatos().BuscarPorEmail(adminA).Id, clienteId=new UsuarioDatos().BuscarPorEmail(clienteA).Id;
        Niega(()=>servicio.SolicitarDesdeTotalManager(adminId,localA,adminId,"rol",hora),"Un administrador no actúa como TotalManager en datos");
        long antes=Convert.ToInt64(Escalar("SELECT COUNT(*) FROM dbo.RecuperacionesContrasena"));
        servicio.SolicitarDesdeTotalManager(managerId,localB,adminId,"cruzado",hora);
        servicio.SolicitarDesdeTotalManager(managerId,localA,clienteId,"cliente",hora);
        servicio.SolicitarDesdeTotalManager(managerId,localA,managerId,"global",hora);
        Ok(Convert.ToInt64(Escalar("SELECT COUNT(*) FROM dbo.RecuperacionesContrasena"))==antes,"Las parejas usuario/local manipuladas y los clientes no son objetivos del panel global");
        servicio.Solicitar(adminB,localB,"expiracion",hora);Procesar(hora);Uri vencido=Enlace(adminB);
        Ok(!servicio.EsValida(Ref(vencido),Token(vencido),hora.AddMinutes(31)),"El enlace vence a los 30 minutos");
        servicio.Solicitar(clienteA,localA,"cliente",hora);Procesar(hora);Uri concurrente=Enlace(clienteA);
        servicio.Solicitar(clienteA,localA,"otro-enlace",hora.AddMinutes(3));Procesar(hora.AddMinutes(3));Uri segundo=Enlace(clienteA);
        bool[] cambios=Task.WhenAll(Enumerable.Range(0,2).Select(_=>Task.Run(()=>servicio.Restablecer(Ref(concurrente),Token(concurrente),hash,hora)))).GetAwaiter().GetResult();
        Ok(cambios.Count(x=>x)==1,"Dos consumos concurrentes producen un solo cambio");Procesar(hora);
        Ok(!servicio.EsValida(Ref(segundo),Token(segundo),hora.AddMinutes(3)),"Cambiar la contraseña invalida las otras solicitudes de esa cuenta");
        servicio.Solicitar(manager,null,"global",hora);Procesar(hora);Uri global=Enlace(manager);
        Ok(servicio.EsValida(Ref(global),Token(global),hora)&&new UsuarioDatos().BuscarTotalManagerPorId(managerId)!=null,"TotalManager puede recuperar su propio acceso global");
        using(var sesionGlobal=Cliente())
        {
            Login(sesionGlobal,manager).GetAwaiter().GetResult();
            Ok(servicio.Restablecer(Ref(global),Token(global),hash,hora)
                &&Get(sesionGlobal,"/TotalManager.aspx").GetAwaiter().GetResult().Codigo==403,
                "La recuperación global también revoca la sesión de TotalManager");
        }
        Procesar(hora.AddMinutes(3));
        servicio.Solicitar(adminA,localA,"pausado",hora);new GestionBarberiasDatos().CambiarEstado(managerId,localA,false);
        int cuantos=buzón.Mensajes.Count;Procesar(hora);
        Ok(buzón.Mensajes.Count==cuantos&&!servicio.EsValida(Ref(Enlace(recepcionA)),Token(Enlace(recepcionA)),hora),"La pausa del local invalida enlaces y cancela correos pendientes");
        new GestionBarberiasDatos().CambiarEstado(managerId,localA,true);
        servicio.Solicitar(adminB,localB,"reintento",hora.AddMinutes(3));
        var fallo=new FallaUnaVez();Procesar(hora.AddMinutes(3),fallo);
        Ok(fallo.Intentos==1&&(int)Escalar("SELECT COUNT(*) FROM dbo.CorreosRecuperacion WHERE Estado=0 AND UltimoError='IOException'")==1,"Un fallo transitorio queda pendiente sin guardar detalles privados");
        Ok(Procesar(hora.AddMinutes(4),fallo)==0&&fallo.Intentos==1,"El reintento respeta la espera programada");
        Ok(Procesar(hora.AddMinutes(6),fallo)==1&&fallo.Intentos==2,"El reintento recupera el envío después de un fallo");
        DateTime limite=hora.AddMinutes(10);long registros=Convert.ToInt64(Escalar("SELECT COUNT(*) FROM dbo.IntentosRecuperacion"));
        for(int i=0;i<12;i++)servicio.Solicitar("ausente@example.test",null,"ip-limitada",limite);
        Ok(Convert.ToInt64(Escalar("SELECT COUNT(*) FROM dbo.IntentosRecuperacion"))-registros==8,"El límite por origen también cubre correos inexistentes");
        servicio.Solicitar(adminA,localA,"lease",hora.AddMinutes(9));
        var lease=datos.TomarCorreo(hora.AddMinutes(9));Ok(lease!=null&&datos.TomarCorreo(hora.AddMinutes(9))==null,"Dos procesadores no toman el mismo correo durante la reserva");
        datos.CompletarCorreo(lease,0,hora.AddMinutes(9));
        var claveAjena=ConfiguracionCorreo.Cargar(n=>n=="BARBERUP_RESET_KEY"?Convert.ToBase64String(CriptografiaRecuperacion.Nonce()):Environment.GetEnvironmentVariable(n));
        cuantos=buzón.Mensajes.Count;new ProcesadorCorreos(claveAjena,buzón,reloj:()=>hora.AddMinutes(15)).Procesar(20);
        Ok(buzón.Mensajes.Count==cuantos,"Una clave de servidor distinta no produce enlaces inválidos para enviar");
        servicio.Solicitar(adminB,localB,"email-cambiado",hora.AddMinutes(18));
        Sql("UPDATE dbo.Usuarios SET EmailAcceso=N'cambiado-"+marca+"@example.test' WHERE EmailAcceso=N'"+adminB+"';");
        cuantos=buzón.Mensajes.Count;Procesar(hora.AddMinutes(18));
        Ok(buzón.Mensajes.Count==cuantos,"Un cambio de correo cancela envíos dirigidos a la dirección anterior");
        foreach(string valor in new[]{"http://barberup.online/","https://usuario:clave@barberup.online/","https://barberup.online/?otro=1"})
        {
            bool rechazado=false;try{ConfiguracionCorreo.Cargar(n=>n=="BARBERUP_PUBLIC_URL"?valor:Environment.GetEnvironmentVariable(n));}
            catch(System.Configuration.ConfigurationErrorsException){rechazado=true;}
            Ok(rechazado,"La configuración rechaza una URL pública insegura: "+(valor.StartsWith("http:")?"sin TLS":valor.Contains("@")?"credenciales":"query"));
        }
        Ok((int)Escalar("SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.RecuperacionesContrasena') AND name IN('Token','Contrasena','Texto','Url')")==0,"La base no guarda el enlace ni el secreto en texto");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios WHERE PasswordHash NOT LIKE 'pbkdf2-sha256$%'")==0,"Las cuentas mantienen contraseñas con hash PBKDF2");
    }
    private sealed class Capturador:IEnviadorCorreo{public readonly List<MensajeCorreo> Mensajes=new List<MensajeCorreo>();public void Enviar(MensajeCorreo m){Mensajes.Add(m);}}
    private sealed class FallaUnaVez:IEnviadorCorreo{public int Intentos;public void Enviar(MensajeCorreo m){if(++Intentos==1)throw new IOException("Detalle privado simulado");}}
}
