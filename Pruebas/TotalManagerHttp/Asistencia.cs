using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Datos;
using Dominio;

internal static partial class Program
{
    private const string RutaAgenda = "/AgendaRecepcion.aspx";

    private static int InsertarTurno(int local, int cliente, int barbero, int servicio, DateTime fecha, string estado)
    {
        using (var c = new SqlConnection(cadena))
        using (var q = new SqlCommand("INSERT dbo.Turnos(BarberiaId,ClienteId,BarberoId,ServicioId,FechaHora,Estado) OUTPUT INSERTED.Id VALUES(@L,@C,@B,@S,@F,@E);", c))
        {
            q.Parameters.AddWithValue("@L", local); q.Parameters.AddWithValue("@C", cliente);
            q.Parameters.AddWithValue("@B", barbero); q.Parameters.AddWithValue("@S", servicio);
            q.Parameters.Add("@F", System.Data.SqlDbType.DateTime2).Value = fecha; q.Parameters.AddWithValue("@E", estado);
            c.Open(); return (int)q.ExecuteScalar();
        }
    }
    private static string EstadoDe(int turno) => (string)Escalar("SELECT Estado FROM dbo.Turnos WHERE Id=" + turno);
    private static async Task<Pagina> VerAgenda(HttpClient c)
    {
        var d = Campos((await Get(c, RutaAgenda)).Html); d[Prefijo + "btnVerAgenda"] = "Ver Turnos";
        return await Post(c, RutaAgenda, d);
    }
    private static string Boton(Pagina p, string id) =>
        Regex.Match(WebUtility.HtmlDecode(p.Html), @"__doPostBack\('(?<n>[^']*\$" + id + @")'").Groups["n"].Value;
    private static Dictionary<string, string> Marca(Pagina p, string boton)
    { var d = Campos(p.Html); d["__EVENTTARGET"] = boton; d["__EVENTARGUMENT"] = ""; d["BarberiaId"] = localB.ToString(); return d; }
    private static async Task<string> Visitas(HttpClient c) =>
        Regex.Match((await Get(c, "/b/norte-" + marca + "/mi-cuenta")).Html, "lblVisitas\"[^>]*>(\\d+)<").Groups[1].Value;

    private static async Task ProbarAsistencia()
    {
        // La misma restricción que tienen la base local y la del hosting.
        Escalar("ALTER TABLE dbo.Turnos ADD CONSTRAINT CK_Turnos_Estado CHECK(Estado IN(N'Confirmado',N'Cancelado',N'Atendido',N'NoAsistio'))");
        string correo = "cliente-" + marca + "@example.test";
        int cliente = new UsuarioDatos().BuscarPorEmail(correo).ClienteId.Value;
        int barbero = (int)Escalar("SELECT MAX(Id) FROM dbo.Barberos WHERE BarberiaId=" + localA);
        int servicio = (int)Escalar("SELECT MAX(Id) FROM dbo.Servicios WHERE BarberiaId=" + localA);
        int turno = InsertarTurno(localA, cliente, barbero, servicio, HorarioTurnos.Ahora, "Confirmado");
        ProbarAsistenciaEnDatos(turno, cliente, barbero, servicio);

        using (var recepcion = Cliente()) using (var otra = Cliente()) using (var duenio = Cliente())
        {
            await Login(recepcion, recepcionA); await Login(otra, adminB); await Login(duenio, correo);
            Verificar(await Visitas(duenio) == "0", "Mi cuenta comienza sin visitas registradas");
            Verificar((await Get(duenio, RutaAgenda)).Codigo == 403, "Un cliente no abre la agenda para marcar su asistencia");
            var agenda = await VerAgenda(recepcion);
            string atendido = Boton(agenda, "btnAtendido");
            Verificar(atendido.Length > 0 && Boton(agenda, "btnNoAsistio").Length > 0 && Boton(agenda, "btnCancelarTurno").Length == 0,
                "Un turno que ya empezó ofrece la asistencia y no la cancelación");
            var ajena = await VerAgenda(otra);
            Verificar(ajena.Codigo == 200 && Boton(ajena, "btnAtendido").Length == 0 && !ajena.Html.Contains("Cliente Norte"),
                "La agenda de otra barbería no muestra el turno");
            await Post(otra, RutaAgenda, Marca(ajena, atendido));
            var cruzado = await Post(otra, RutaAgenda, Marca(agenda, atendido));
            Verificar(cruzado.Codigo >= 400 && EstadoDe(turno) == "Confirmado", "El personal de otra barbería no puede marcar el turno ni reutilizar el formulario");

            agenda = await Post(recepcion, RutaAgenda, Marca(agenda, atendido));
            Verificar(agenda.Codigo == 200 && EstadoDe(turno) == "Atendido" && WebUtility.HtmlDecode(agenda.Html).Contains("registrado como: Atendido"),
                "Recepción marca Atendido por HTTP");
            Verificar(await Visitas(duenio) == "1", "Atendido suma una visita en Mi cuenta");
            Verificar(Boton(agenda, "btnAtendido").Length == 0, "Un turno atendido ofrece solamente la corrección");
            agenda = await Post(recepcion, RutaAgenda, Marca(agenda, Boton(agenda, "btnNoAsistio")));
            Verificar(EstadoDe(turno) == "NoAsistio" && WebUtility.HtmlDecode(agenda.Html).Contains("<td>No asistió</td>") && await Visitas(duenio) == "0",
                "Corregir a No asistió descuenta la visita");
        }
    }

    private static void ProbarAsistenciaEnDatos(int turno, int cliente, int barbero, int servicio)
    {
        var datos = new TurnoDatos();
        Verificar(!datos.RegistrarAsistencia(turno, EstadoTurno.Atendido, localB) && EstadoDe(turno) == "Confirmado",
            "Datos rechaza marcar un turno con el local de otra barbería");
        Verificar(!datos.RegistrarAsistencia(turno, EstadoTurno.Cancelado, localA) && !datos.RegistrarAsistencia(turno, EstadoTurno.Confirmado, localA),
            "La asistencia solo admite Atendido o No asistió");
        int cancelado = InsertarTurno(localA, cliente, barbero, servicio, HorarioTurnos.Ahora.AddDays(-2), "Cancelado");
        Verificar(!datos.RegistrarAsistencia(cancelado, EstadoTurno.Atendido, localA) && EstadoDe(cancelado) == "Cancelado",
            "Un turno cancelado no se puede marcar");

        DateTime martes = HorarioTurnos.Ahora.Date.AddDays(14); while (martes.DayOfWeek != DayOfWeek.Tuesday) martes = martes.AddDays(1);
        int futuro = InsertarTurno(localA, cliente, barbero, servicio, martes.AddHours(12), "Confirmado");
        Verificar(!datos.RegistrarAsistencia(futuro, EstadoTurno.Atendido, localA) && EstadoDe(futuro) == "Confirmado", "Un turno futuro no se puede marcar");
        // Estados forzados en SQL para comprobar la ocupación sin depender de la hora de la prueba.
        Escalar("UPDATE dbo.Turnos SET Estado=N'Atendido' WHERE Id=" + futuro);
        Verificar(!datos.GuardarTurno(cliente, barbero, servicio, martes.AddHours(12), localA)
            && !datos.ObtenerHorariosDisponibles(barbero, martes, 30, localA).Contains(martes.AddHours(12)), "Un turno atendido sigue ocupando su horario");
        Escalar("UPDATE dbo.Turnos SET Estado=N'NoAsistio' WHERE Id=" + futuro);
        Verificar(datos.ObtenerHorariosDisponibles(barbero, martes, 30, localA).Contains(martes.AddHours(12)), "No asistió libera el horario del barbero");
    }
}
