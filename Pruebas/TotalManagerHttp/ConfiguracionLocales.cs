using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Datos;
using Dominio;

internal static partial class Program
{
    private static Dictionary<string,string> FormularioLocal(Pagina pagina,string nombre,bool global=false,string prefijo="54",string numero="1100000001")
    {
        var campos=Campos(pagina.Html);
        string p=(global?"":Prefijo)+"formularioLocal$";
        campos[p+"txtNombreLocal"]=nombre;
        campos[p+"ddlPaisTelefono"]=prefijo;campos[p+"txtTelefonoLocal"]=numero;
        campos[p+"ddlPaisWhatsAppLocal"]=prefijo;campos[p+"txtWhatsAppLocal"]=numero.Substring(0,numero.Length-1)+"2";
        campos[p+"txtInstagramLocal"]="@norte_prueba";
        campos[p+"txtAperturaLocal"]="10:00";campos[p+"txtCierreLocal"]="18:00";
        campos[p+"chkDiasLocal$0"]="2";campos[p+"chkDiasLocal$2"]="8";campos[p+"chkDiasLocal$4"]="32";
        campos[p+"btnGuardarLocal"]="Guardar cambios";
        return campos;
    }

    private static async Task ProbarConfiguracionLocales()
    {
        var datos=new ConfiguracionBarberiaDatos();
        int idA=new UsuarioDatos().BuscarPorEmail(adminA).Id, idB=new UsuarioDatos().BuscarPorEmail(adminB).Id;
        int idRecepcion=new UsuarioDatos().BuscarPorEmail(recepcionA).Id;
        int idCliente=new UsuarioDatos().BuscarPorEmail("cliente-"+marca+"@example.test").Id;
        var inicial=datos.Leer(idA,0,localA);
        Verificar(inicial.Telefono=="" && inicial.WhatsApp=="" && inicial.Instagram=="" && inicial.Horario.Dias==124,
            "Una barbería nueva comienza sin contactos de demostración ni datos de otro local");
        Rechaza(()=>datos.Leer(idA,0,localB),"Datos impide leer la configuración de otra barbería desde Administración");
        Rechaza(()=>datos.Leer(idRecepcion,0,localA),"Recepción no puede configurar los datos públicos");
        Rechaza(()=>datos.Leer(idCliente,0,localA),"Un cliente no puede configurar los datos públicos");
        Rechaza(()=>datos.Leer(idA,1,localA),"La configuración verifica la versión vigente de credenciales");
        foreach(string instagram in new[]{"javascript:alert(1)","https://instagram.com.ejemplo.test/norte","https://usuario@instagram.com/norte","https://www.instagram.com/norte/?otra=1","norte/otra"})
            Rechaza(()=>ReglasConfiguracionBarberia.NormalizarInstagram(instagram),"Un enlace de Instagram ajeno o inválido se rechaza");
        Verificar(ReglasConfiguracionBarberia.NormalizarInstagram("https://www.instagram.com/estudio_norte/")=="estudio_norte",
            "Un enlace oficial de Instagram se convierte en un usuario público válido");
        Rechaza(()=>new HorarioAtencionBarberia(0,540,1260),"El horario exige al menos un día de atención");
        Rechaza(()=>new HorarioAtencionBarberia(124,1100,540),"El horario no admite un cierre anterior a la apertura");

        using(var a=Cliente()) using(var b=Cliente()) using(var recepcion=Cliente()) using(var cliente=Cliente()) using(var manager=Cliente()) using(var publico=Cliente())
        {
            await Login(a,adminA);await Login(b,adminB);await Login(recepcion,recepcionA);
            await Login(cliente,"cliente-"+marca+"@example.test");await Login(manager,emailManager);
            var formulario=await Get(a,"/ConfiguracionBarberia.aspx");
            Verificar(formulario.Codigo==200 && formulario.SinCache && formulario.Html.Contains("Datos de tu barber"),"Administración abre la configuración propia sin caché");
            Verificar((await Get(recepcion,"/ConfiguracionBarberia.aspx")).Codigo==403 && (await Get(cliente,"/ConfiguracionBarberia.aspx")).Codigo==403,
                "Recepción y Cliente no abren el formulario de configuración");
            Verificar((await Get(a,"/ConfigurarLocal.aspx?local="+localB)).Codigo==403,"Administración no entra al editor global de TotalManager");
            var cambio=FormularioLocal(formulario,"Estudio Norte");
            cambio["BarberiaId"]=localB.ToString();cambio["UsuarioId"]=idB.ToString();
            var guardado=await Post(a,"/ConfiguracionBarberia.aspx?local="+localB,cambio);
            Verificar(guardado.Codigo==200 && guardado.Html.Contains("quedaron guardados"),"Administración guarda nombre, contactos y horarios por HTTP");
            var norte=datos.Leer(idA,0,localA);var sur=datos.Leer(idB,0,localB);
            Verificar(norte.Nombre=="Estudio Norte" && norte.Telefono=="541100000001" && norte.WhatsApp=="541100000002" && norte.Instagram=="norte_prueba" && norte.Horario.Dias==42
                && sur.Telefono=="" && sur.Nombre!=norte.Nombre,"Los IDs manipulados no cambian la barbería autorizada ni contaminan otro local");
            var faltaToken=FormularioLocal(await Get(a,"/ConfiguracionBarberia.aspx"),"No debe guardarse");
            faltaToken.Remove(Prefijo+"formularioLocal$hfTokenLocal");
            Verificar((await Post(a,"/ConfiguracionBarberia.aspx",faltaToken)).Codigo==400 && datos.Leer(idA,0,localA).Nombre=="Estudio Norte",
                "Un POST sin el token del formulario no modifica la configuración");
            var cruzado=await Post(b,"/ConfiguracionBarberia.aspx",FormularioLocal(await Get(a,"/ConfiguracionBarberia.aspx"),"Formulario cruzado"));
            Verificar((cruzado.Codigo==400 || cruzado.Codigo==500) && datos.Leer(idB,0,localB).Nombre==sur.Nombre,"El formulario de un administrador no puede reutilizarse en otra barbería");
            var formGlobal=await Get(manager,"/ConfigurarLocal.aspx?local="+localB);
            Verificar(formGlobal.Codigo==200 && formGlobal.SinCache,"TotalManager abre los datos del local elegido sin caché");
            var cambioSur=FormularioLocal(formGlobal,"Estudio Sur",true,"55","1100000003");
            cambioSur["formularioLocal$txtInstagramLocal"]="sur_prueba";
            var guardadoSur=await Post(manager,"/ConfigurarLocal.aspx?local="+localB,cambioSur);
            Verificar(guardadoSur.Codigo==200 && datos.Leer(idB,0,localB).Nombre=="Estudio Sur","TotalManager también puede configurar una barbería");
            var globalCruzado=await Post(manager,"/ConfigurarLocal.aspx?local="+localA,FormularioLocal(await Get(manager,"/ConfigurarLocal.aspx?local="+localB),"Cruce de local",true));
            Verificar(globalCruzado.Codigo==400 && datos.Leer(idA,0,localA).Nombre=="Estudio Norte","El token global se vincula también al local seleccionado");
            var inicioA=await Get(publico,"/b/norte-"+marca);var inicioB=await Get(publico,"/b/sur-"+marca);
            Verificar(inicioA.Codigo==200 && inicioA.Html.Contains("<h1>Estudio Norte</h1>") && inicioA.Html.Contains("https://wa.me/541100000002")
                && inicioA.Html.Contains("https://www.instagram.com/norte_prueba/") && inicioA.Html.Contains("tel:+541100000001"),
                "El inicio y el pie muestran el nombre y los enlaces reales de la barbería A");
            Verificar(inicioB.Codigo==200 && inicioB.Html.Contains("<h1>Estudio Sur</h1>") && inicioB.Html.Contains("sur_prueba")
                && !inicioB.Html.Contains("541100000002") && !inicioA.Html.Contains("sur_prueba"),"Dos páginas públicas no mezclan contactos ni Instagram");
            Verificar(!inicioA.Html.Contains("5555-0100") && !inicioA.Html.Contains("contacto de demostración"),"Se eliminaron los contactos globales de demostración");
            var vacios=FormularioLocal(await Get(a,"/ConfiguracionBarberia.aspx"),"Estudio Norte");
            foreach(string campo in new[]{"txtTelefonoLocal","txtWhatsAppLocal","txtInstagramLocal"})vacios[Prefijo+"formularioLocal$"+campo]="";
            await Post(a,"/ConfiguracionBarberia.aspx",vacios);
            var sinContactos=await Get(publico,"/b/norte-"+marca);
            Verificar(!sinContactos.Html.Contains("https://wa.me/") && !sinContactos.Html.Contains("https://www.instagram.com/") && !sinContactos.Html.Contains("tel:+"),
                "Los datos de contacto vacíos se ocultan sin usar información de otra barbería");
            await Post(a,"/ConfiguracionBarberia.aspx",FormularioLocal(await Get(a,"/ConfiguracionBarberia.aspx"),"Estudio Norte"));
            var inadecuado=FormularioLocal(await Get(a,"/ConfiguracionBarberia.aspx"),"No debe persistir");inadecuado[Prefijo+"formularioLocal$txtInstagramLocal"]="https://ejemplo.test/perfil";
            await Post(a,"/ConfiguracionBarberia.aspx",inadecuado);
            Verificar(datos.Leer(idA,0,localA).Nombre=="Estudio Norte","Un formulario inválido no guarda parcialmente el nombre");
            ProbarHorarioPorLocal(datos,idA);
            var solicitud=datos.Leer(idA,0,localA);solicitud.Id=localB;solicitud.Slug="cambiar-enlace";solicitud.Activo=false;
            datos.Guardar(idA,0,localA,solicitud);
            var persistido=datos.Leer(idA,0,localA);
            Verificar(persistido.Slug=="norte-"+marca && persistido.Activo,"Editar datos públicos no cambia enlaces, estados ni la identidad del local");
            solicitud.Nombre="Estudio <Prueba>";datos.Guardar(idA,0,localA,solicitud);
            var escapado=await Get(publico,"/b/norte-"+marca);
            Verificar(escapado.Html.Contains("Estudio &lt;Prueba&gt;") && !escapado.Html.Contains("<h1>Estudio <Prueba>"),"El nombre del local se codifica al mostrarlo como HTML");
            solicitud.Nombre="Estudio Norte";datos.Guardar(idA,0,localA,solicitud);
            using(var c=new SqlConnection(cadena)){c.Open();Ejecutar(c,"UPDATE dbo.Barberias SET Activo=0 WHERE Id="+localA);}
            Rechaza(()=>datos.Leer(idA,0,localA),"Un local pausado no conserva permisos de edición de Administración");
            Verificar(datos.Leer(managerId,0,localA).Nombre=="Estudio Norte","TotalManager puede consultar un local pausado para asistirlo");
            using(var c=new SqlConnection(cadena)){c.Open();Ejecutar(c,"UPDATE dbo.Barberias SET Activo=1 WHERE Id="+localA+"; UPDATE dbo.Usuarios SET VersionCredenciales=1 WHERE Id="+idA);}
            Verificar((await Get(a,"/ConfiguracionBarberia.aspx")).Codigo==403,"Una sesión administrativa revocada pierde acceso a la configuración");
            Rechaza(()=>datos.Guardar(idA,0,localA,solicitud),"Datos rechaza una versión de credenciales anterior al guardar");
        }
    }

    private static void ProbarHorarioPorLocal(ConfiguracionBarberiaDatos datos,int admin)
    {
        DateTime lunes=HorarioTurnos.Ahora.Date.AddDays(4);while(lunes.DayOfWeek!=DayOfWeek.Monday)lunes=lunes.AddDays(1);
        int servicio,barberoA,barberoB;
        using(var c=new SqlConnection(cadena))
        {
            c.Open();
            using(var q=new SqlCommand("INSERT dbo.Servicios(BarberiaId,Nombre,Precio,DuracionMinutos,Activo) OUTPUT INSERTED.Id VALUES(@Local,N'Corte de prueba',100,30,1);",c)){q.Parameters.AddWithValue("@Local",localA);servicio=(int)q.ExecuteScalar();}
            using(var q=new SqlCommand("INSERT dbo.Barberos(BarberiaId,Nombre,Apellido,Activo) OUTPUT INSERTED.Id VALUES(@Local,N'Horario',N'Prueba',1);",c)){q.Parameters.AddWithValue("@Local",localA);barberoA=(int)q.ExecuteScalar();q.Parameters["@Local"].Value=localB;barberoB=(int)q.ExecuteScalar();}
        }
        // B conserva un horario distinto para verificar la disponibilidad de cada local.
        var sur=datos.Leer(managerId,0,localB);sur.Horario=HorarioAtencionBarberia.Predeterminado;datos.Guardar(managerId,0,localB,sur);
        var turnos=new TurnoDatos();
        var disponibles=turnos.ObtenerHorariosDisponibles(barberoA,lunes,30,localA);
        Verificar(disponibles.First().TimeOfDay==TimeSpan.FromHours(10) && disponibles.Last().TimeOfDay==TimeSpan.FromHours(17.5)
            && turnos.ObtenerHorariosDisponibles(barberoB,lunes,30,localB).Count==0,"La disponibilidad respeta los días y las horas de cada barbería");
        int cliente=new UsuarioDatos().BuscarPorEmail("cliente-"+marca+"@example.test").ClienteId.Value;
        Verificar(!turnos.GuardarTurno(cliente,barberoA,servicio,lunes.AddHours(9),localA)
            && turnos.GuardarTurno(cliente,barberoA,servicio,lunes.AddHours(10),localA)
            && !turnos.GuardarTurno(cliente,barberoA,servicio,lunes.AddHours(18),localA),"Guardar una reserva valida apertura y cierre vigentes en SQL");
        int turno=(int)Escalar("SELECT Id FROM dbo.Turnos WHERE BarberiaId="+localA+" AND ServicioId="+servicio);
        Verificar(!turnos.ReprogramarTurno(turno,lunes.AddHours(9),localA),"Reprogramar tampoco permite salir del horario del local");
        var norte=datos.Leer(admin,0,localA);norte.Horario=new HorarioAtencionBarberia(124,660,1080);datos.Guardar(admin,0,localA,norte);
        Verificar((string)Escalar("SELECT Estado FROM dbo.Turnos WHERE Id="+turno)=="Confirmado","Cambiar los horarios del local conserva las reservas ya confirmadas");
    }
}
