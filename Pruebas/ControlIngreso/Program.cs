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
using System.Web.Script.Serialization;
using Aplicación_de_turnos_Barberia.Seguridad;
using BarberUP.Seguridad;

internal static class Program
{
    private static readonly string marca = Guid.NewGuid().ToString("N").Substring(0,12);
    private static readonly string db = "BarberUP_Login_Test_"+marca;
    private static readonly List<string> pruebas = new List<string>();
    private static readonly string master = "Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static string cadena, correo, clave;
    private static Process iis;
    private const string Url = "http://localhost:53627";
    private const string Prefijo = "ctl00$ContentPlaceHolder1$";
    private static ControlIntentosIngresoSql NuevoControl() => new ControlIntentosIngresoSql(()=>new SqlConnection(cadena));
    private static int Main()
    {
        var anterior = Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        bool creada=false, correcto=false;
        try
        {
            if (!File.Exists("Web/Web.csproj") || !Regex.IsMatch(db,@"\ABarberUP_Login_Test_[a-f0-9]{12}\z")) throw new InvalidOperationException("Ejecutar desde la raíz del repositorio.");
            using(var c=new SqlConnection(master)){ c.Open(); Ejecutar(c,"CREATE DATABASE ["+db+"];"); creada=true; }
            cadena=new SqlConnectionStringBuilder(master){InitialCatalog=db}.ConnectionString;
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",cadena);
            Preparar();
            ProbarSql();
            IniciarIis();
            ProbarHttp().GetAwaiter().GetResult();
            correcto=true;
            Console.WriteLine("Comprobaciones="+pruebas.Count);
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message);return 1;}
        finally
        {
            if(iis!=null){if(!iis.HasExited){iis.StandardInput.WriteLine("q");if(!iis.WaitForExit(5000)){iis.Kill();iis.WaitForExit();}}iis.Dispose();}
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",anterior);
            bool eliminada=false;
            if(creada && Regex.IsMatch(db,@"\ABarberUP_Login_Test_[a-f0-9]{12}\z"))
            {
                SqlConnection.ClearAllPools();
                using(var c=new SqlConnection(master)){c.Open();Ejecutar(c,"ALTER DATABASE ["+db+"] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ["+db+"];");eliminada=true;}
            }
            File.WriteAllText("Pruebas/ControlIngreso/resultado.json",new JavaScriptSerializer().Serialize(new{Correcto=correcto,Pruebas=pruebas,BaseTemporalEliminada=eliminada,MensajesEnviados=0}),new UTF8Encoding(true));
            Console.WriteLine("Base temporal eliminada="+eliminada);
        }
    }
    private static void Ejecutar(SqlConnection c,string sql){using(var q=new SqlCommand(sql,c))q.ExecuteNonQuery();}
    private static void Sql(string sql){using(var c=new SqlConnection(cadena)){c.Open();Ejecutar(c,sql);}}
    private static object Escalar(string sql){using(var c=new SqlConnection(cadena)){c.Open();using(var q=new SqlCommand(sql,c))return q.ExecuteScalar();}}
    private static void Ok(bool condicion,string nombre){if(!condicion)throw new InvalidOperationException("Falló: "+nombre);pruebas.Add(nombre);Console.WriteLine("OK: "+nombre);}
    private static void Limpiar()=>Sql("DELETE FROM dbo.ControlIntentosIngreso;");
    private static string Migracion()=>File.ReadAllText("BaseDeDatos/15_Local_ControlIntentosIngreso.sql").Replace("N'BarberiaDB'","N'"+db+"'");
    private static void Preparar()
    {
        using(var c=new SqlConnection(cadena))
        {
            c.Open();
            using(var q=new SqlCommand(File.ReadAllText("Pruebas/RegistroHttp/Esquema.sql").Replace("BarberUP_HTTP_Test_","BarberUP_Login_Test_"),c)){q.Parameters.AddWithValue("@Marca",marca);q.ExecuteNonQuery();}
            Ejecutar(c,"DROP TABLE dbo.ControlIntentosIngreso;");
            Ejecutar(c,Migracion());
        }
        correo="ingreso-"+marca+"@example.test";
        clave=Guid.NewGuid().ToString("N");
        using(var c=new SqlConnection(cadena))
        using(var q=new SqlCommand("INSERT dbo.Usuarios(BarberiaId,EmailAcceso,Perfil,ClienteId,PasswordHash) VALUES(1,@Email,2,NULL,@Hash);",c))
        {q.Parameters.AddWithValue("@Email",correo);q.Parameters.AddWithValue("@Hash",Contrasenas.GenerarHash(clave));c.Open();q.ExecuteNonQuery();}
    }
    private static void ProbarSql()
    {
        for(int n=0;n<10;n++)Ok(NuevoControl().Reservar(n%2==0?" Cuenta@Example.test ":"cuenta@example.test","192.0.2."+(n+1)).Permitido,"Reserva de cuenta "+(n+1));
        var vence=(DateTime)Escalar("SELECT VenceUtc FROM dbo.ControlIntentosIngreso WHERE Tipo=1;");
        var limite=NuevoControl().Reservar("CUENTA@example.test","198.51.100.1");
        Ok(!limite.Permitido && limite.EsperaSegundos>0 && limite.EsperaSegundos<=901,"La cuenta se limita sin depender del origen ni de una instancia en memoria");
        Ok((DateTime)Escalar("SELECT VenceUtc FROM dbo.ControlIntentosIngreso WHERE Tipo=1;")==vence,"Rechazar no prolonga la pausa");
        Sql(Migracion());
        Ok(!NuevoControl().Reservar("cuenta@example.test","198.51.100.2").Permitido,"Reaplicar la migración no reinicia contadores");
        Limpiar();
        var simultaneas=Enumerable.Range(0,24).Select(_=>Task.Run(()=>NuevoControl().Reservar("paralelo@example.test","192.0.2.40").Permitido)).ToArray();
        Task.WaitAll(simultaneas);
        Ok(simultaneas.Count(t=>t.Result)==10,"24 reservas simultáneas admiten exactamente 10");
        Limpiar();
        for(int n=0;n<100;n++)if(!NuevoControl().Reservar("origen-"+n+"@example.test",n%2==0?"::ffff:192.0.2.50":"192.0.2.50").Permitido)throw new InvalidOperationException("Límite prematuro.");
        Ok(!NuevoControl().Reservar("otro@example.test","192.0.2.50").Permitido,"El origen limita aunque roten los correos; IPv4 y su representación IPv6 comparten contador");
        Ok(NuevoControl().Reservar("independiente@example.test","192.0.2.51").Permitido,"Otro origen y otra cuenta conservan su acceso");
        Sql("UPDATE dbo.ControlIntentosIngreso SET VenceUtc=DATEADD(MINUTE,-1,SYSUTCDATETIME());");
        Ok(NuevoControl().Reservar("origen-0@example.test","192.0.2.50").Permitido,"El vencimiento habilita otra vez sin intervención manual");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.ControlIntentosIngreso;")==2,"Se limpian las huellas vencidas");
        Limpiar();
    }
    private static void IniciarIis()
    {
        var inicio=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"IIS Express/iisexpress.exe"),"/path:\""+Path.Combine(Directory.GetCurrentDirectory(),"Web")+"\" /port:53627 /systray:false /clr:v4.0")
        {UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
        iis=Process.Start(inicio);iis.OutputDataReceived+=(_,e)=>{};iis.ErrorDataReceived+=(_,e)=>{};iis.BeginOutputReadLine();iis.BeginErrorReadLine();
        for(int n=0;n<100;n++)
        {
            if(iis.HasExited)throw new InvalidOperationException("No pudo iniciarse el IIS de prueba.");
            try{using(var s=new System.Net.Sockets.TcpClient()){s.Connect("localhost",53627);return;}}
            catch(System.Net.Sockets.SocketException){System.Threading.Thread.Sleep(100);}
        }
        throw new InvalidOperationException("El IIS de prueba no abrió su puerto.");
    }
    private static HttpClient Cliente()=>new HttpClient(new HttpClientHandler{CookieContainer=new CookieContainer(),AllowAutoRedirect=false}){BaseAddress=new Uri(Url),Timeout=TimeSpan.FromSeconds(45)};
    private static async Task<HttpResponseMessage> Login(HttpClient c,string email,string password,string ruta="/Ingresar.aspx")
    {
        string html;
        using(var get=await c.GetAsync(ruta)){html=await get.Content.ReadAsStringAsync();if(get.StatusCode!=HttpStatusCode.OK)throw new InvalidOperationException("No abrió el formulario: "+(int)get.StatusCode);}
        var campos=new Dictionary<string,string>();
        foreach(Match m in Regex.Matches(html,"<input\\b[^>]*>",RegexOptions.IgnoreCase))
        {
            var a=Regex.Matches(m.Value,"(?<n>[\\w:-]+)\\s*=\\s*[\"'](?<v>[^\"']*)[\"']").Cast<Match>().ToDictionary(x=>x.Groups["n"].Value,x=>WebUtility.HtmlDecode(x.Groups["v"].Value),StringComparer.OrdinalIgnoreCase);
            if(a.ContainsKey("type")&&a["type"]=="hidden"&&a.ContainsKey("name"))campos[a["name"]]=a.ContainsKey("value")?a["value"]:"";
        }
        if(!campos.ContainsKey("__VIEWSTATE"))throw new InvalidOperationException("No hay ViewState.");
        campos[Prefijo+"txtEmail"]=email;campos[Prefijo+"txtPassword"]=password;campos[Prefijo+"btnIngresar"]="Ingresar";
        using(var cuerpo=new FormUrlEncodedContent(campos))return await c.PostAsync(ruta,cuerpo);
    }
    private static async Task ProbarHttp()
    {
        using(var c=Cliente())
        {
            for(int n=0;n<10;n++)using(var r=await Login(c,n%2==0?correo:correo.ToUpperInvariant(),"Incorrecta",n%2==0?"/Ingresar.aspx":"/b/http-a-"+marca+"/ingresar"))
                if((int)r.StatusCode!=200)throw new InvalidOperationException("No procesó un intento admitido: "+(int)r.StatusCode);
            using(var r=await Login(c,correo,clave))Ok((int)r.StatusCode==429 && r.Headers.RetryAfter!=null && r.Headers.CacheControl.NoStore,"HTTP aplica 429 y Retry-After antes de aceptar una clave correcta");
        }
        using(var otro=Cliente())
        {
            otro.DefaultRequestHeaders.Add("X-Forwarded-For","203.0.113.60");
            using(var r=await Login(otro,correo,clave))Ok((int)r.StatusCode==429,"Otra sesión y un encabezado de origen no reinician el límite");
            using(var r=await otro.GetAsync("/Administracion.aspx"))Ok((int)r.StatusCode==302 && r.Headers.Location.ToString().IndexOf("ingresar",StringComparison.OrdinalIgnoreCase)>=0,"El ingreso bloqueado no crea permisos de administrador");
        }
        Sql("UPDATE dbo.ControlIntentosIngreso SET Intentos=100 WHERE Tipo=2;");
        using(var c=Cliente())using(var r=await Login(c,"ausente@example.test","Incorrecta"))Ok((int)r.StatusCode==429,"HTTP limita un origen aunque cambie de cuenta");
        Limpiar();
        using(var c=Cliente())using(var r=await Login(c,correo,clave))Ok((int)r.StatusCode==302 && r.Headers.Location.ToString().Contains("Administracion.aspx"),"Al vencer/limpiar la pausa una cuenta válida puede ingresar");
        Sql("EXEC sys.sp_rename N'dbo.ControlIntentosIngreso',N'ControlIngresoFueraDeServicio';");
        try{using(var c=Cliente())using(var r=await Login(c,correo,clave))Ok((int)r.StatusCode==503,"Sin el control SQL el ingreso se rechaza, no se omite la protección");}
        finally{Sql("EXEC sys.sp_rename N'dbo.ControlIngresoFueraDeServicio',N'ControlIntentosIngreso';");}
    }
}
