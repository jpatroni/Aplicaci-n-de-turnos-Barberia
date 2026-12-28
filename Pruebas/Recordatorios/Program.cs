using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Datos;
using Dominio;
using Notificaciones;
using Aplicación_de_turnos_Barberia.Seguridad;
using MailKit.Net.Smtp;

internal static class Program
{
    private static readonly string marca=Guid.NewGuid().ToString("N").Substring(0,12);
    private static readonly string db="BarberUP_Rem_Test_"+marca;
    private static readonly List<string> pruebas=new List<string>();
    private static readonly RecordatorioTurnoDatos datos=new RecordatorioTurnoDatos();
    private static readonly TurnoDatos turnos=new TurnoDatos();
    private static string cadena,repo,anterior;
    private static int clienteA,clienteB,numero;
    private static bool creada,completo;
    private static ConfiguracionCorreo config;
    private sealed class Reserva { public int Id,Local;public DateTime Fecha;public DateTime Aviso=>HorarioTurnos.A_Utc(Fecha).AddHours(-24); }
    private static int Main()
    {
        repo=Directory.GetCurrentDirectory();anterior=Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        try
        {
            if(!File.Exists(Path.Combine(repo,"Web","Web.csproj"))||!Regex.IsMatch(db,@"\ABarberUP_Rem_Test_[a-f0-9]{12}\z"))throw new InvalidOperationException("Entorno de prueba inválido.");
            using(var c=new SqlConnection(Maestra())){c.Open();Ejecutar(c,"CREATE DATABASE ["+db+"];");creada=true;}
            cadena=new SqlConnectionStringBuilder(Maestra()){InitialCatalog=db}.ConnectionString;
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",cadena);Preparar();
            var variables=new Dictionary<string,string>{{"BARBERUP_MAIL_ENABLED","true"},{"BARBERUP_MAIL_HOST","smtp.example.test"},{"BARBERUP_MAIL_PORT","465"},
                {"BARBERUP_MAIL_FROM","noreply@example.test"},{"BARBERUP_MAIL_PASSWORD","simulada"},{"BARBERUP_PUBLIC_URL","https://example.test/"},
                {"BARBERUP_RESET_KEY",Convert.ToBase64String(CriptografiaRecuperacion.Nonce())}};
            config=ConfiguracionCorreo.Cargar(n=>variables.TryGetValue(n,out var v)?v:null);
            CrearClientes();ProbarProgramacion();ProbarCancelacionYReprogramacion();ProbarBajas();ProbarConcurrenciaYReintentos();ProbarLimitesYAislamiento();
            completo=true;Console.WriteLine("Resultado=Correcto; comprobaciones="+pruebas.Count);return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message);return 1;}
        finally
        {
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",anterior);bool eliminada=false;
            if(creada)
            {
                SqlConnection.ClearAllPools();using(var c=new SqlConnection(Maestra()))
                {
                    c.Open();Ejecutar(c,"ALTER DATABASE ["+db+"] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ["+db+"];");
                    using(var q=new SqlCommand("SELECT DB_ID(@Db)",c)){q.Parameters.AddWithValue("@Db",db);eliminada=q.ExecuteScalar()==DBNull.Value;}
                }
            }
            File.WriteAllText(Path.Combine(repo,"Pruebas","Recordatorios","resultado-2026-12-15.json"),new JavaScriptSerializer().Serialize(new
                {Resultado=completo?"Correcto":"Fallido",Comprobaciones=pruebas,BaseTemporalEliminada=eliminada,CorreosRealesEnviados=0}),new UTF8Encoding(true));
            Console.WriteLine("Base temporal eliminada="+eliminada+"; correos reales enviados=0");
        }
    }
    private static string Maestra()=>"Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static void Ejecutar(SqlConnection c,string sql){using(var q=new SqlCommand(sql,c))q.ExecuteNonQuery();}
    private static void Sql(string sql,params object[] pares)
    {using(var c=new SqlConnection(cadena)){c.Open();using(var q=new SqlCommand(sql,c)){for(int i=0;i<pares.Length;i+=2)q.Parameters.AddWithValue((string)pares[i],pares[i+1]);q.ExecuteNonQuery();}}}
    private static object Escalar(string sql,params object[] pares)
    {using(var c=new SqlConnection(cadena)){c.Open();using(var q=new SqlCommand(sql,c)){for(int i=0;i<pares.Length;i+=2)q.Parameters.AddWithValue((string)pares[i],pares[i+1]);return q.ExecuteScalar();}}}
    private static void Ok(bool v,string mensaje){if(!v)throw new InvalidOperationException("Fallo: "+mensaje);pruebas.Add(mensaje);Console.WriteLine("OK: "+mensaje);}
    private static void Preparar()
    {
        using(var c=new SqlConnection(cadena))
        {
            c.Open();string sql=File.ReadAllText(Path.Combine(repo,"Pruebas","RegistroHttp","Esquema.sql")).Replace("BarberUP_HTTP_Test_","BarberUP_Rem_Test_");
            using(var q=new SqlCommand(sql,c)){q.Parameters.AddWithValue("@Marca",marca);q.ExecuteNonQuery();}
            foreach(string f in new[]{"07_Local_TurnosPorBarberia.sql","08_Local_CuentasYClientesPorBarberia.sql","09_Local_EnlacesDeRegistro.sql","10_Local_RecuperacionContrasenas.sql","11_Local_RecordatoriosTurnos.sql"})
                Ejecutar(c,File.ReadAllText(Path.Combine(repo,"BaseDeDatos",f)).Replace("N'BarberiaDB'","N'"+db+"'"));
            Ejecutar(c,File.ReadAllText(Path.Combine(repo,"BaseDeDatos","11_Local_RecordatoriosTurnos.sql")).Replace("N'BarberiaDB'","N'"+db+"'"));
        }
        Ok(true,"La migración de recordatorios es repetible en la base aislada");
    }
    private static void CrearClientes()
    {
        string hash=Contrasenas.GenerarHash(Convert.ToBase64String(CriptografiaRecuperacion.Nonce()));
        for(int local=1;local<=2;local++) new RegistroDatos().RegistrarCliente(new Cliente{Nombre=local==1?"Cliente Norte":"Cliente Sur",Apellido="Prueba",Telefono="1111222233",Email="cliente-"+local+"-"+marca+"@example.test"},hash,local);
        clienteA=(int)Escalar("SELECT Id FROM dbo.Clientes WHERE BarberiaId=1");clienteB=(int)Escalar("SELECT Id FROM dbo.Clientes WHERE BarberiaId=2");
    }
    private static Reserva Reservar(int local=1,DateTime? fecha=null)
    {
        DateTime dia=HorarioTurnos.Ahora.Date.AddDays(3+numero++);while(!ReglasTurno.EsDiaDeAtencion(dia))dia=dia.AddDays(1);
        DateTime elegida=fecha??dia.AddHours(9+numero%10);
        while((int)Escalar("SELECT COUNT(*) FROM dbo.Turnos WHERE BarberiaId=@Local AND FechaHora=@Fecha", "@Local",local,"@Fecha",elegida)>0)elegida=elegida.AddMinutes(30);
        if(!turnos.GuardarTurno(local==1?clienteA:clienteB,local,local,elegida,local))throw new InvalidOperationException("No se pudo guardar una reserva de prueba.");
        return new Reserva{Id=(int)Escalar("SELECT Id FROM dbo.Turnos WHERE BarberiaId=@Local AND FechaHora=@Fecha","@Local",local,"@Fecha",elegida),Local=local,Fecha=elegida};
    }
    private static int Procesar(DateTime ahora,IEnviadorCorreo emisor)=>new ProcesadorRecordatorios(config,emisor,reloj:()=>ahora).Procesar(20);
    private static int Estado(Reserva r)=>(int)(byte)Escalar("SELECT Estado FROM dbo.RecordatoriosTurnos WHERE TurnoId=@Id AND FechaHoraLocal=@Fecha","@Id",r.Id,"@Fecha",r.Fecha);
    private static void ProbarProgramacion()
    {
        var a=Reservar();var b=Reservar(2,a.Fecha);var buzon=new Buzon();
        Ok(datos.Preparar(DateTime.UtcNow)==2,"Se programan las reservas activas de dos locales");
        Ok(datos.Preparar(DateTime.UtcNow)==0,"Preparar dos veces no duplica recordatorios");
        DateTime programado=(DateTime)Escalar("SELECT ProgramadoUtc FROM dbo.RecordatoriosTurnos WHERE TurnoId=@Id","@Id",a.Id);
        Ok(programado==a.Aviso&&programado.Hour==a.Fecha.AddHours(3).Hour,"SQL calcula 24 horas antes usando la zona de Argentina");
        Ok(HorarioTurnos.DesdeUtc(a.Aviso.AddHours(24))==a.Fecha,"La conversión UTC y la hora del negocio coinciden");
        Ok(Procesar(a.Aviso.AddTicks(-1),buzon)==0,"Un recordatorio no se envía antes de su hora");
        Ok(Procesar(a.Aviso,buzon)==2,"Al cumplirse 24 horas se envía un aviso para cada reserva");
        var norte=buzon.Mensajes.Single(m=>m.Para.Contains("cliente-1-"));var sur=buzon.Mensajes.Single(m=>m.Para.Contains("cliente-2-"));
        Ok(norte.Texto.Contains("HTTP A "+marca)&&!norte.Texto.Contains("HTTP B "+marca)&&sur.Texto.Contains("HTTP B "+marca)&&!sur.Texto.Contains("HTTP A "+marca),"El texto y el destinatario permanecen dentro de su barbería");
        Ok(norte.Texto.Contains("/b/http-a-"+marca+"/ingresar")&&!norte.Texto.Contains("/b/http-b-"),"El enlace del correo abre el local correspondiente");
        Ok(norte.Texto.Contains(a.Fecha.ToString("HH:mm"))&&norte.Texto.Contains("Servicio: API A")&&norte.Texto.Contains("Barbero: Barbero A"),"El correo contiene hora local, servicio y barbero vigentes");
        Ok(Procesar(a.Aviso.AddMinutes(1),buzon)==0&&buzon.Mensajes.Count==2,"Un reinicio no vuelve a enviar los recordatorios aceptados");
        Ok(Estado(a)==1&&Estado(b)==1,"La aceptación del envío queda registrada en SQL");
    }
    private static void ProbarCancelacionYReprogramacion()
    {
        var cancelado=Reservar();datos.Preparar(DateTime.UtcNow);Ok(turnos.CancelarTurno(cancelado.Id,1),"El recorrido normal permite cancelar la reserva");
        var buzon=new Buzon();Ok(Procesar(cancelado.Aviso,buzon)==0&&Estado(cancelado)==2,"Cancelar impide enviar el aviso pendiente");
        var original=Reservar();datos.Preparar(DateTime.UtcNow);var nuevaFecha=original.Fecha.AddMinutes(30);
        Ok(turnos.ReprogramarTurno(original.Id,nuevaFecha,1),"El recorrido normal permite reprogramar la reserva");
        datos.Preparar(DateTime.UtcNow);var actual=new Reserva{Id=original.Id,Local=1,Fecha=nuevaFecha};
        Ok(Estado(original)==2&&Estado(actual)==0,"Reprogramar cancela el aviso anterior y programa la nueva fecha");
        Ok(Procesar(original.Aviso,buzon)==0&&Procesar(actual.Aviso,buzon)==1&&buzon.Mensajes.Single().Texto.Contains(nuevaFecha.ToString("HH:mm")),"La notificación se envía con la fecha reprogramada");
        var regreso=Reservar();datos.Preparar(DateTime.UtcNow);turnos.ReprogramarTurno(regreso.Id,regreso.Fecha.AddMinutes(30),1);datos.Preparar(DateTime.UtcNow);
        turnos.ReprogramarTurno(regreso.Id,regreso.Fecha,1);datos.Preparar(DateTime.UtcNow);
        Ok(Estado(regreso)==0&&(int)Escalar("SELECT COUNT(*) FROM dbo.RecordatoriosTurnos WHERE TurnoId=@Id AND Estado=0","@Id",regreso.Id)==1,"Volver al horario original reactiva un único aviso todavía no enviado");
        turnos.CancelarTurno(regreso.Id,1);datos.Preparar(DateTime.UtcNow);
    }
    private static void ProbarBajas()
    {
        foreach(string tabla in new[]{"Barberias","Clientes","Barberos","Servicios"})
        {
            var reserva=Reservar();datos.Preparar(DateTime.UtcNow);int id=tabla=="Clientes"?clienteA:1;
            Sql("UPDATE dbo."+tabla+" SET Activo=0 WHERE Id=@Id","@Id",id);
            var buzon=new Buzon();Ok(Procesar(reserva.Aviso,buzon)==0&&Estado(reserva)==2,"La baja de "+tabla+" cancela el envío pendiente");
            Sql("UPDATE dbo."+tabla+" SET Activo=1 WHERE Id=@Id","@Id",id);turnos.CancelarTurno(reserva.Id,1);datos.Preparar(DateTime.UtcNow);
        }
        var correo=Reservar();datos.Preparar(DateTime.UtcNow);
        Sql("UPDATE dbo.Clientes SET Email=@Email WHERE Id=@Id","@Email","actual-"+marca+"@example.test","@Id",clienteA);
        var actual=new Buzon();Procesar(correo.Aviso,actual);
        Ok(actual.Mensajes.Single().Para=="actual-"+marca+"@example.test","El recordatorio usa el correo vigente de la ficha del cliente");
    }
    private static void ProbarConcurrenciaYReintentos()
    {
        var reserva=Reservar();int[] preparados=Task.WhenAll(Enumerable.Range(0,2).Select(_=>Task.Run(()=>datos.Preparar(DateTime.UtcNow)))).GetAwaiter().GetResult();
        Ok(preparados.Sum()==1,"Dos planificadores concurrentes crean una sola notificación");
        var buzon=new Buzon();int[] envios=Task.WhenAll(Enumerable.Range(0,2).Select(_=>Task.Run(()=>Procesar(reserva.Aviso,buzon)))).GetAwaiter().GetResult();
        Ok(envios.Sum()==1&&buzon.Mensajes.Count==1,"Dos procesadores concurrentes no envían dos veces el mismo aviso");
        var transitorio=Reservar();var fallar=new EmisorFallido(1,false);
        Ok(Procesar(transitorio.Aviso,fallar)==0&&Estado(transitorio)==0,"Un fallo transitorio conserva el mensaje pendiente");
        Ok(Procesar(transitorio.Aviso.AddMinutes(1),fallar)==0&&fallar.Intentos==1,"El reintento espera al momento programado");
        Ok(Procesar(transitorio.Aviso.AddMinutes(2),fallar)==1&&Estado(transitorio)==1,"Un reintento posterior recupera el envío");
        var permanente=Reservar();Procesar(permanente.Aviso,new EmisorFallido(5,true));
        Ok(Estado(permanente)==3,"Un rechazo SMTP permanente no se reintenta indefinidamente");
        var agotado=Reservar();var fallos=new EmisorFallido(20,false);for(int i=0;i<5;i++)Procesar(agotado.Aviso.AddMinutes(i*10),fallos);
        Ok(Estado(agotado)==3&&fallos.Intentos==5,"Los fallos transitorios tienen un máximo de cinco intentos");
        Ok((string)Escalar("SELECT UltimoError FROM dbo.RecordatoriosTurnos WHERE TurnoId=@Id","@Id",agotado.Id)=="IOException","El diagnóstico persistido no guarda el texto privado del proveedor");
        var anulado=Reservar();var fallo=new EmisorFallido(1,false);Procesar(anulado.Aviso,fallo);turnos.CancelarTurno(anulado.Id,1);
        Ok(Procesar(anulado.Aviso.AddMinutes(2),fallo)==0&&fallo.Intentos==1&&Estado(anulado)==2,"La cancelación también detiene los reintentos");
        var lease=Reservar();datos.Preparar(DateTime.UtcNow);var primero=datos.Tomar(lease.Aviso);
        Ok(primero!=null&&datos.Tomar(lease.Aviso.AddMinutes(4))==null,"Una reserva de envío impide tomar el mismo mensaje durante cinco minutos");
        var segundo=datos.Tomar(lease.Aviso.AddMinutes(6));datos.Completar(primero,1,lease.Aviso.AddMinutes(6));
        Ok(segundo!=null&&segundo.Id==primero.Id&&segundo.LeaseId!=primero.LeaseId&&Estado(lease)==0,"Un procesador detenido libera el mensaje y el propietario anterior no puede completarlo");
        datos.Completar(segundo,2,lease.Aviso.AddMinutes(6),"PruebaFinalizada");turnos.CancelarTurno(lease.Id,1);
    }
    private static void ProbarLimitesYAislamiento()
    {
        var ultimoMomento=Reservar();Sql("UPDATE dbo.Turnos SET AgendaActualizadaUtc=@Agenda WHERE Id=@Id","@Agenda",ultimoMomento.Aviso.AddSeconds(1),"@Id",ultimoMomento.Id);
        var buzon=new Buzon();Ok(Procesar(ultimoMomento.Aviso.AddMinutes(1),buzon)==0&&(int)Escalar("SELECT COUNT(*) FROM dbo.RecordatoriosTurnos WHERE TurnoId=@Id","@Id",ultimoMomento.Id)==0,"Una reserva hecha con menos de 24 horas no genera un recordatorio vencido");
        var legado=Reservar();Sql("UPDATE dbo.Turnos SET AgendaActualizadaUtc=NULL WHERE Id=@Id","@Id",legado.Id);datos.Preparar(DateTime.UtcNow);
        Ok(Procesar(legado.Aviso,buzon)==1,"Una reserva anterior a la migración se incorpora si todavía estaba a más de 24 horas");
        var tarde=Reservar();datos.Preparar(DateTime.UtcNow);
        Ok(Procesar(tarde.Aviso.AddHours(1),new Buzon())==0&&Estado(tarde)==2,"Un servidor inactivo más de una hora no envía recordatorios fuera de ventana");
        var recuperar=Reservar();Ok(Procesar(recuperar.Aviso.AddMinutes(20),new Buzon())==1,"El proceso recupera avisos debidos dentro de la hora de tolerancia");
        var frontera=Reservar();datos.Preparar(DateTime.UtcNow);
        bool bloqueado=false;try{Sql("UPDATE dbo.RecordatoriosTurnos SET ClienteId=@Ajeno WHERE TurnoId=@Id","@Ajeno",clienteB,"@Id",frontera.Id);}catch(SqlException ex){bloqueado=ex.Number==547;}
        Ok(bloqueado,"SQL impide asociar al recordatorio un cliente de otra barbería");
        var tomado=datos.Tomar(frontera.Aviso);turnos.CancelarTurno(frontera.Id,1);
        Ok(datos.LeerVigente(tomado,frontera.Aviso)==null,"Se vuelve a validar el turno después de reservar el mensaje para enviar");datos.Completar(tomado,2,frontera.Aviso);
        var incoherente=Reservar();datos.Preparar(DateTime.UtcNow);Sql("UPDATE dbo.Clientes SET Email=N'correo-invalido' WHERE Id=@Id","@Id",clienteA);
        Ok(Procesar(incoherente.Aviso,new Buzon())==0&&Estado(incoherente)==2,"Un correo inválido se descarta sin intentar SMTP");
        Ok((int)Escalar("SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.RecordatoriosTurnos') AND name IN('Password','Contrasena','Texto','Token')")==0,"La cola no almacena contraseñas ni cuerpos de correo");
    }
    private sealed class Buzon:IEnviadorCorreo
    {public readonly List<MensajeCorreo> Mensajes=new List<MensajeCorreo>();public void Enviar(MensajeCorreo m){lock(Mensajes)Mensajes.Add(m);}}
    private sealed class EmisorFallido:IEnviadorCorreo
    {
        private readonly int maximo;private readonly bool permanente;public int Intentos;
        public EmisorFallido(int maximo,bool permanente){this.maximo=maximo;this.permanente=permanente;}
        public void Enviar(MensajeCorreo m)
        {Intentos++;if(Intentos>maximo)return;if(permanente)throw new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, SmtpStatusCode.MailboxUnavailable,"Detalle privado");throw new IOException("Detalle privado");}
    }
}
