using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Aplicación_de_turnos_Barberia.Seguridad;
using Datos;
using Dominio;
using Newtonsoft.Json.Linq;
using Notificaciones;

internal static class Program
{
    private static readonly string marca=Guid.NewGuid().ToString("N").Substring(0,12);
    private static readonly string db="BarberUP_WAQ_Test_"+marca;
    private static readonly List<string> comprobaciones=new List<string>();
    private static readonly RecordatorioWhatsAppDatos datos=new RecordatorioWhatsAppDatos();
    private static readonly TurnoDatos turnos=new TurnoDatos();
    private static readonly PreferenciaWhatsAppDatos permisos=new PreferenciaWhatsAppDatos();
    private static readonly int[] clientes=new int[3],usuarios=new int[3];
    private static string repo,cadena;
    private static bool creada,correcto;
    private static int numero;
    private sealed class Reserva { public int Id,Local; public DateTime Fecha; public DateTime Aviso=>HorarioTurnos.A_Utc(Fecha).AddHours(-24); }

    private static int Main()
    {
        repo=Directory.GetCurrentDirectory(); string anterior=Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        try
        {
            if(!File.Exists(Path.Combine(repo,"Web","Web.csproj")) || !Regex.IsMatch(db,@"\ABarberUP_WAQ_Test_[a-f0-9]{12}\z"))throw new InvalidOperationException("Entorno de prueba inválido.");
            using(var c=new SqlConnection(Maestra())) { c.Open(); Ejecutar(c,"CREATE DATABASE ["+db+"];"); creada=true; }
            cadena=new SqlConnectionStringBuilder(Maestra()){InitialCatalog=db}.ConnectionString;
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",cadena);
            Preparar(); ProbarProgramacion().GetAwaiter().GetResult(); ProbarCambios().GetAwaiter().GetResult();
            ProbarBajas().GetAwaiter().GetResult(); ProbarConcurrencia().GetAwaiter().GetResult();
            ProbarResultadosInciertos().GetAwaiter().GetResult(); ProbarLimites().GetAwaiter().GetResult();
            correcto=true;
            Console.WriteLine("RESULTADO: "+comprobaciones.Count+" comprobaciones correctas; mensajes reales=0."); return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message); return 1; }
        finally
        {
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",anterior); bool eliminada=false;
            if(creada && Regex.IsMatch(db,@"\ABarberUP_WAQ_Test_[a-f0-9]{12}\z"))
            {
                SqlConnection.ClearAllPools(); using(var c=new SqlConnection(Maestra()))
                {
                    c.Open(); Ejecutar(c,"ALTER DATABASE ["+db+"] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ["+db+"];");
                    using(var q=new SqlCommand("SELECT DB_ID(@Db)",c)) {q.Parameters.AddWithValue("@Db",db);eliminada=q.ExecuteScalar()==DBNull.Value;}
                }
            }
            File.WriteAllText(Path.Combine(repo,"Pruebas","RecordatoriosWhatsApp","resultado-2026-12-19.json"),
                new JavaScriptSerializer().Serialize(new{Resultado=correcto?"Correcto":"Fallido",Comprobaciones=comprobaciones,BaseTemporalEliminada=eliminada,MensajesReales=0}));
            Console.WriteLine("Base temporal eliminada="+eliminada+"; sin conexión a Meta ni SMTP.");
        }
    }

    private static string Maestra()=>"Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static void Ejecutar(SqlConnection c,string sql){using(var q=new SqlCommand(sql,c))q.ExecuteNonQuery();}
    private static object Sql(string sql,params object[] pares)
    {
        using(var c=new SqlConnection(cadena)) {c.Open();using(var q=new SqlCommand(sql,c)){for(int i=0;i<pares.Length;i+=2)q.Parameters.AddWithValue((string)pares[i],pares[i+1]);return q.ExecuteScalar();}}
    }
    private static void Ok(bool condicion,string mensaje){if(!condicion)throw new InvalidOperationException("Fallo: "+mensaje);comprobaciones.Add(mensaje);Console.WriteLine("OK: "+mensaje);}
    private static void Rechaza<T>(Action accion,string mensaje) where T:Exception
    {try{accion();}catch(T){Ok(true,mensaje);return;}throw new InvalidOperationException("Se aceptó: "+mensaje);}
    private static string Telefono(int local)=>"54110000000"+local;
    private static void Permiso(int local,bool permite,string telefono=null)=>permisos.GuardarPropia(usuarios[local-1],0,local,telefono??Telefono(local),permite);
    private static int Estado(Reserva r)=>(byte)Sql("SELECT Estado FROM dbo.RecordatoriosWhatsApp WHERE BarberiaId=@Local AND TurnoId=@Turno AND FechaHoraLocal=@Fecha","@Local",r.Local,"@Turno",r.Id,"@Fecha",r.Fecha);
    private static Task<int> Procesar(Reserva r,EmisorSimulado emisor,DateTime? ahora=null)=>new ProcesadorRecordatoriosWhatsApp(r.Local,emisor,reloj:()=>ahora??r.Aviso).ProcesarAsync(20);

    private static void Preparar()
    {
        using(var c=new SqlConnection(cadena))
        {
            c.Open();string esquema=File.ReadAllText(Path.Combine(repo,"Pruebas","RegistroHttp","Esquema.sql")).Replace("BarberUP_HTTP_Test_","BarberUP_WAQ_Test_");
            using(var q=new SqlCommand(esquema,c)){q.Parameters.AddWithValue("@Marca",marca);q.ExecuteNonQuery();}
            foreach(string archivo in new[]{"07_Local_TurnosPorBarberia.sql","08_Local_CuentasYClientesPorBarberia.sql","09_Local_EnlacesDeRegistro.sql","10_Local_RecuperacionContrasenas.sql","11_Local_RecordatoriosTurnos.sql","12_Local_PreferenciasWhatsApp.sql","13_Local_RecordatoriosWhatsApp.sql","13_Local_RecordatoriosWhatsApp.sql"})
                Ejecutar(c,File.ReadAllText(Path.Combine(repo,"BaseDeDatos",archivo)).Replace("N'BarberiaDB'","N'"+db+"'"));
        }
        string clave;using(var azar=RandomNumberGenerator.Create()){var bytes=new byte[24];azar.GetBytes(bytes);clave=Convert.ToBase64String(bytes);}
        string hash=Contrasenas.GenerarHash(clave);
        for(int i=0;i<3;i++)
        {
            int local=i==1?2:1;string email="cliente-"+i+"-"+marca+"@example.test";
            new RegistroDatos().RegistrarCliente(new Cliente{Nombre="Cliente de prueba "+i,Apellido="Ficticio",Telefono="1111222233",Email=email},hash,local);
            var cuenta=new UsuarioDatos().BuscarPorEmail(email);usuarios[i]=cuenta.Id;clientes[i]=cuenta.ClienteId.Value;
        }
        Ok((int)Sql("SELECT COUNT(*) FROM dbo.RecordatoriosWhatsApp")==0,"La migración repetible prepara una cola vacía, sin activar envíos");
    }

    private static Reserva Reservar(int local=1,DateTime? fecha=null)
    {
        DateTime dia=HorarioTurnos.Ahora.Date.AddDays(4+numero++);while(!ReglasTurno.EsDiaDeAtencion(dia))dia=dia.AddDays(1);
        DateTime elegida=fecha??dia.AddHours(10+numero%7);
        while((int)Sql("SELECT COUNT(*) FROM dbo.Turnos WHERE BarberiaId=@Local AND FechaHora=@Fecha","@Local",local,"@Fecha",elegida)>0)elegida=elegida.AddMinutes(30);
        if(!turnos.GuardarTurno(clientes[local-1],local,local,elegida,local))throw new InvalidOperationException("No se pudo guardar una reserva ficticia.");
        return new Reserva{Id=(int)Sql("SELECT Id FROM dbo.Turnos WHERE BarberiaId=@Local AND FechaHora=@Fecha","@Local",local,"@Fecha",elegida),Local=local,Fecha=elegida};
    }

    private static async Task ProbarProgramacion()
    {
        var a=Reservar();var b=Reservar(2,a.Fecha);
        Ok(datos.Preparar(1,DateTime.UtcNow)==0 && datos.Preparar(2,DateTime.UtcNow)==0,"No se programan mensajes sin consentimiento");
        Permiso(1,true);Permiso(2,true);
        Ok(datos.Preparar(1,DateTime.UtcNow)==1 && datos.Preparar(2,DateTime.UtcNow)==1,"Se programa un aviso autorizado por cada barbería");
        Ok(datos.Preparar(1,DateTime.UtcNow)==0,"Preparar otra vez no duplica el aviso de WhatsApp");
        DateTime hora=(DateTime)Sql("SELECT ProgramadoUtc FROM dbo.RecordatoriosWhatsApp WHERE TurnoId=@Id","@Id",a.Id);
        Ok(hora==a.Aviso && HorarioTurnos.DesdeUtc(a.Aviso.AddHours(24))==a.Fecha,"El aviso corresponde a 24 horas antes del turno en Argentina");
        var colaCorreo=new RecordatorioTurnoDatos();colaCorreo.Preparar(DateTime.UtcNow);
        using var emisorA=new EmisorSimulado(1);using var emisorB=new EmisorSimulado(2);
        Ok(await Procesar(a,emisorA,a.Aviso.AddTicks(-1))==0 && emisorA.Llamadas==0,"El emisor no se invoca antes de la hora programada");
        int[] enviados=await Task.WhenAll(Procesar(a,emisorA),Procesar(b,emisorB));
        Ok(enviados.Sum()==2 && Estado(a)==1 && Estado(b)==1,"A las 24 horas se registra la aceptación simulada de ambas barberías");
        var jsonA=emisorA.Transporte.Solicitudes.Single();var jsonB=emisorB.Transporte.Solicitudes.Single();
        Ok((string)jsonA["to"]==Telefono(1) && (string)jsonB["to"]==Telefono(2)
            && (string)jsonA["template"]["name"]=="barberup_recordatorio_turno_v1" && (string)jsonA["template"]["language"]["code"]=="es_AR",
            "El procesador llega al JSON real del enviador con plantilla, idioma y destinatario propios");
        var valoresA=jsonA["template"]["components"][0]["parameters"].Select(p=>(string)p["text"]).ToArray();
        var valoresB=jsonB["template"]["components"][0]["parameters"].Select(p=>(string)p["text"]).ToArray();
        Ok(valoresA.Length==6 && valoresA[0]=="Cliente de prueba 0" && valoresA[1]=="HTTP A "+marca
            && valoresB[0]=="Cliente de prueba 1" && valoresB[1]=="HTTP B "+marca && valoresA[3]==a.Fecha.ToString("HH:mm"),
            "Los seis valores respetan la reserva y no mezclan clientes, locales ni hora");
        Ok(emisorA.Transporte.Token=="token-ficticio-local-1" && emisorB.Transporte.Token=="token-ficticio-local-2","Los dos emisores simulados conservan credenciales distintas");
        Ok(await Procesar(a,emisorA,a.Aviso.AddMinutes(1))==0 && emisorA.Llamadas==1,"Un reinicio no repite una solicitud aceptada");
        Ok((int)Sql("SELECT COUNT(*) FROM dbo.RecordatoriosTurnos WHERE Estado=0")==2,"El envío de WhatsApp no consume los avisos pendientes de correo");
        var correo=new CorreoSimulado();var config=ConfiguracionCorreo.Cargar(nombre=>ConfiguracionCorreoFicticia(nombre));
        Ok(new ProcesadorRecordatorios(config,correo,reloj:()=>a.Aviso).Procesar(20)==2 && correo.Mensajes.Count==2,
            "Los dos recordatorios de mail se procesan por separado con SMTP simulado");
        Ok((int)Sql("SELECT COUNT(*) FROM dbo.RecordatoriosWhatsApp WHERE Estado=1")==2,"Procesar el correo no altera la aceptación de WhatsApp");
    }

    private static async Task ProbarCambios()
    {
        using var emisor=new EmisorSimulado(1);
        var cancelado=Reservar();datos.Preparar(1,DateTime.UtcNow);turnos.CancelarTurno(cancelado.Id,1);
        Ok(await Procesar(cancelado,emisor)==0 && Estado(cancelado)==2,"Cancelar el turno descarta su aviso de WhatsApp");
        var original=Reservar();datos.Preparar(1,DateTime.UtcNow);DateTime nueva=original.Fecha.AddMinutes(30);
        Ok(turnos.ReprogramarTurno(original.Id,nueva,1),"Se reprograma la reserva por el recorrido normal");
        datos.Preparar(1,DateTime.UtcNow);var actual=new Reserva{Id=original.Id,Local=1,Fecha=nueva};
        Ok(Estado(original)==2 && Estado(actual)==0,"Reprogramar cancela el aviso viejo y prepara la nueva fecha");
        Ok(await Procesar(original,emisor)==0 && await Procesar(actual,emisor)==1,"Solo se procesa el aviso correspondiente al nuevo horario");
        var regreso=Reservar();datos.Preparar(1,DateTime.UtcNow);
        turnos.ReprogramarTurno(regreso.Id,regreso.Fecha.AddMinutes(30),1);datos.Preparar(1,DateTime.UtcNow);
        turnos.ReprogramarTurno(regreso.Id,regreso.Fecha,1);datos.Preparar(1,DateTime.UtcNow);
        Ok(Estado(regreso)==0 && (int)Sql("SELECT COUNT(*) FROM dbo.RecordatoriosWhatsApp WHERE TurnoId=@Id AND Estado=0","@Id",regreso.Id)==1,
            "Volver al horario original reactiva un solo aviso que todavía no había comenzado");
        turnos.CancelarTurno(regreso.Id,1);
        var retirado=Reservar();datos.Preparar(1,DateTime.UtcNow);Permiso(1,false);
        Ok(await Procesar(retirado,emisor)==0 && Estado(retirado)==2,"Retirar el consentimiento antes de enviar cancela el aviso");
        turnos.CancelarTurno(retirado.Id,1);Permiso(1,true);
        var telefono=Reservar();datos.Preparar(1,DateTime.UtcNow);Permiso(1,true,"541100000099");
        Ok(await Procesar(telefono,emisor)==1 && (string)emisor.Transporte.Solicitudes.Last()["to"]=="541100000099",
            "Antes de iniciar se toma el número autorizado vigente, no un contacto viejo");
        Permiso(1,true);
        var tomado=Reservar();datos.Preparar(1,tomado.Aviso);var lease=datos.Tomar(1,tomado.Aviso);Permiso(1,false);
        Ok(datos.ComenzarEnvio(lease,1,tomado.Aviso)==null,"Se revalida el consentimiento después de reservar el mensaje");
        datos.CancelarPendiente(lease,1,tomado.Aviso);turnos.CancelarTurno(tomado.Id,1);Permiso(1,true);
    }

    private static async Task ProbarBajas()
    {
        foreach(string tabla in new[]{"Barberias","Clientes","Barberos","Servicios"})
        {
            var reserva=Reservar();datos.Preparar(1,DateTime.UtcNow);int id=tabla=="Clientes"?clientes[0]:1;
            Sql("UPDATE dbo."+tabla+" SET Activo=0 WHERE Id=@Id","@Id",id);
            using var emisor=new EmisorSimulado(1);
            Ok(await Procesar(reserva,emisor)==0 && Estado(reserva)==2 && emisor.Llamadas==0,"La baja de "+tabla+" impide invocar el emisor");
            Sql("UPDATE dbo."+tabla+" SET Activo=1 WHERE Id=@Id","@Id",id);turnos.CancelarTurno(reserva.Id,1);
        }
        var ajeno=Reservar();datos.Preparar(1,DateTime.UtcNow);
        Sql("UPDATE dbo.PreferenciasWhatsAppClientes SET UsuarioId=@Otro WHERE BarberiaId=1 AND ClienteId=@Cliente","@Otro",usuarios[2],"@Cliente",clientes[0]);
        using var otro=new EmisorSimulado(1);
        Ok(await Procesar(ajeno,otro)==0 && Estado(ajeno)==2,"Una autorización atribuida a otra cuenta de la misma barbería no habilita el envío");
        Sql("UPDATE dbo.PreferenciasWhatsAppClientes SET UsuarioId=@Propio WHERE BarberiaId=1 AND ClienteId=@Cliente","@Propio",usuarios[0],"@Cliente",clientes[0]);
        turnos.CancelarTurno(ajeno.Id,1);
    }

    private static async Task ProbarConcurrencia()
    {
        var reserva=Reservar();int[] preparados=await Task.WhenAll(Task.Run(()=>datos.Preparar(1,DateTime.UtcNow)),Task.Run(()=>datos.Preparar(1,DateTime.UtcNow)));
        Ok(preparados.Sum()==1,"Dos planificadores concurrentes preparan un único aviso");
        using var emisor=new EmisorSimulado(1);
        int[] enviados=await Task.WhenAll(Procesar(reserva,emisor),Procesar(reserva,emisor));
        Ok(enviados.Sum()==1 && emisor.Llamadas==1,"Dos procesadores no inician dos envíos del mismo mensaje");
        var pendiente=Reservar();datos.Preparar(1,pendiente.Aviso);var primero=datos.Tomar(1,pendiente.Aviso);
        Ok(datos.Tomar(1,pendiente.Aviso.AddMinutes(4))==null,"La reserva previa al envío dura cinco minutos");
        var segundo=datos.Tomar(1,pendiente.Aviso.AddMinutes(6));
        Ok(segundo!=null && segundo.Id==primero.Id && segundo.LeaseId!=primero.LeaseId,"Se recupera una reserva abandonada si el envío no llegó a comenzar");
        Ok(datos.ComenzarEnvio(primero,1,pendiente.Aviso.AddMinutes(6))==null,"El propietario de una reserva vencida no puede iniciar el envío");
        var iniciado=datos.ComenzarEnvio(segundo,1,pendiente.Aviso.AddMinutes(6));
        datos.Completar(primero,1,pendiente.Aviso.AddMinutes(6),EstadoRecordatorioWhatsApp.Aceptado,"wamid.viejo-ficticio");
        Ok(Estado(pendiente)==5,"Un propietario viejo tampoco puede completar el envío del nuevo");
        datos.Completar(iniciado,1,pendiente.Aviso.AddMinutes(6),EstadoRecordatorioWhatsApp.Aceptado,"wamid.recuperado-ficticio");
    }

    private static async Task ProbarResultadosInciertos()
    {
        var fallo=Reservar();using var emisor=new EmisorSimulado(1){Respuesta=()=>Task.FromException<string>(new IOException("Detalle privado del proveedor"))};
        Ok(await Procesar(fallo,emisor)==0 && Estado(fallo)==4,"Un fallo después de iniciar se registra como resultado incierto");
        Ok(await Procesar(fallo,emisor,fallo.Aviso.AddMinutes(6))==0 && emisor.Llamadas==1,"Un resultado incierto no se reenvía automáticamente");
        Ok((string)Sql("SELECT UltimoError FROM dbo.RecordatoriosWhatsApp WHERE TurnoId=@Id","@Id",fallo.Id)=="IOException","El diagnóstico guarda la categoría del error, sin el detalle privado");
        var vacio=Reservar();using var sinId=new EmisorSimulado(1){Respuesta=()=>Task.FromResult("")};
        Ok(await Procesar(vacio,sinId)==0 && Estado(vacio)==4,"Una respuesta sin ID no se anuncia como aceptación");
        var caida=Reservar();datos.Preparar(1,caida.Aviso);var lease=datos.Tomar(1,caida.Aviso);
        var iniciado=datos.ComenzarEnvio(lease,1,caida.Aviso);
        using var nuevo=new EmisorSimulado(1);
        Ok(await Procesar(caida,nuevo,caida.Aviso.AddMinutes(6))==0 && Estado(caida)==4 && nuevo.Llamadas==0,
            "Tras una caída después de iniciar, el reemplazo no vuelve a enviar");
        datos.Completar(iniciado,1,caida.Aviso.AddMinutes(7),EstadoRecordatorioWhatsApp.Aceptado,"wamid.respuesta-tardia-ficticia");
        Ok(Estado(caida)==1,"El propietario original puede registrar una aceptación tardía sin otro envío");
    }

    private static async Task ProbarLimites()
    {
        using var emisor=new EmisorSimulado(1);using var ajeno=new EmisorSimulado(2);
        Rechaza<ArgumentException>(()=>new ProcesadorRecordatoriosWhatsApp(1,ajeno),"El procesador rechaza un emisor de otra barbería");
        Rechaza<ArgumentException>(()=>datos.Preparar(1,DateTime.SpecifyKind(DateTime.Now,DateTimeKind.Unspecified)),"El planificador exige un reloj UTC explícito");
        var ultimo=Reservar();Sql("UPDATE dbo.Turnos SET AgendaActualizadaUtc=@Agenda WHERE Id=@Id","@Agenda",ultimo.Aviso.AddSeconds(1),"@Id",ultimo.Id);
        Ok(await Procesar(ultimo,emisor,ultimo.Aviso.AddMinutes(1))==0 && (int)Sql("SELECT COUNT(*) FROM dbo.RecordatoriosWhatsApp WHERE TurnoId=@Id","@Id",ultimo.Id)==0,
            "Una reserva creada con menos de 24 horas no genera un aviso atrasado");
        var tarde=Reservar();datos.Preparar(1,DateTime.UtcNow);
        Ok(await Procesar(tarde,emisor,tarde.Aviso.AddHours(1))==0 && Estado(tarde)==2,"Al superar una hora de tolerancia se descarta el aviso no iniciado");
        var recuperar=Reservar();
        Ok(await Procesar(recuperar,emisor,recuperar.Aviso.AddMinutes(20))==1,"Un reinicio dentro de la ventana recupera un aviso debido");
        var frontera=Reservar();datos.Preparar(1,DateTime.UtcNow);
        Rechaza<SqlException>(()=>Sql("UPDATE dbo.RecordatoriosWhatsApp SET ClienteId=@Ajeno WHERE TurnoId=@Id","@Ajeno",clientes[1],"@Id",frontera.Id),"SQL rechaza relaciones de WhatsApp con un cliente de otra barbería");
        var lease=datos.Tomar(1,frontera.Aviso);
        Rechaza<ArgumentException>(()=>datos.ComenzarEnvio(lease,2,frontera.Aviso),"La reserva de envío no se puede usar bajo el contexto de otro local");
        datos.CancelarPendiente(lease,1,frontera.Aviso);turnos.CancelarTurno(frontera.Id,1);
        Ok((int)Sql("SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.RecordatoriosWhatsApp') AND name IN('Telefono','Token','Password','Texto')")==0,
            "La cola no duplica teléfonos, credenciales ni cuerpos de mensaje");
    }

    private static string ConfiguracionCorreoFicticia(string nombre)
    {
        var valores=new Dictionary<string,string>{{"BARBERUP_MAIL_ENABLED","true"},{"BARBERUP_MAIL_HOST","smtp.example.test"},{"BARBERUP_MAIL_PORT","465"},
            {"BARBERUP_MAIL_FROM","noreply@example.test"},{"BARBERUP_MAIL_PASSWORD","ficticia"},{"BARBERUP_PUBLIC_URL","https://example.test/"},
            {"BARBERUP_RESET_KEY",Convert.ToBase64String(new byte[32])}};
        return valores.TryGetValue(nombre,out var valor)?valor:null;
    }
    private sealed class CorreoSimulado:IEnviadorCorreo
    { public readonly List<MensajeCorreo> Mensajes=new List<MensajeCorreo>(); public void Enviar(MensajeCorreo mensaje)=>Mensajes.Add(mensaje); }

    private sealed class EmisorSimulado:IEnviadorRecordatorioWhatsApp,IDisposable
    {
        public int BarberiaId {get;}
        public int Llamadas;
        public readonly TransporteFicticio Transporte;
        public Func<Task<string>> Respuesta;
        private readonly HttpClient cliente;
        private readonly EnviadorWhatsApp enviador;
        public EmisorSimulado(int local)
        {
            BarberiaId=local;Transporte=new TransporteFicticio();cliente=new HttpClient(Transporte);
            enviador=new EnviadorWhatsApp(new ConfiguracionWhatsApp{BarberiaId=local,IdNumeroTelefono="100000000000000"+local,TokenAcceso="token-ficticio-local-"+local,VersionApi="v25.0"},cliente);
        }
        public async Task<string> EnviarAsync(string destinatario,string[] valores)
        {
            Interlocked.Increment(ref Llamadas);
            if(Respuesta!=null)return await Respuesta();
            string json=await enviador.EnviarPlantillaAsync(BarberiaId,destinatario,PlantillaRecordatorioWhatsApp.Nombre,PlantillaRecordatorioWhatsApp.Idioma,valores);
            return (string)JObject.Parse(json)["messages"][0]["id"];
        }
        public void Dispose()=>cliente.Dispose();
    }
    private sealed class TransporteFicticio:HttpMessageHandler
    {
        public readonly ConcurrentQueue<JObject> Solicitudes=new ConcurrentQueue<JObject>();
        public string Token;
        private int secuencia;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud,CancellationToken cancelacion)
        {
            cancelacion.ThrowIfCancellationRequested();Token=solicitud.Headers.Authorization.Parameter;
            Solicitudes.Enqueue(JObject.Parse(await solicitud.Content.ReadAsStringAsync()));
            await Task.Yield();
            // No existe transporte de red: la respuesta se fabrica en memoria.
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"messages\":[{\"id\":\"wamid.simulado-"+Interlocked.Increment(ref secuencia)+"\"}]}",Encoding.UTF8,"application/json")};
        }
    }
}
