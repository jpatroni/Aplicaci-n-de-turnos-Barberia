using Dominio;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;

namespace Datos
{
    public class TurnoDatos
    {
        
        public List<DateTime> ObtenerHorariosDisponibles(
            int barberoId, DateTime fecha, int duracionMinutos, int barberiaId)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            if (barberoId <= 0) throw new ArgumentOutOfRangeException(nameof(barberoId));
            List<DateTime> disponibles = new List<DateTime>();

            if (duracionMinutos <= 0)
                throw new ArgumentException("La duración debe ser mayor a cero.");

            var horario = new BarberiaDatos().BuscarActivaPorId(barberiaId)?.Horario;
            if (horario == null) return disponibles;
            DateTime apertura = fecha.Date.Add(horario.Apertura);
            DateTime cierre = fecha.Date.Add(horario.Cierre);


            // Comprueba si el servicio puede entrar en la jornada de ese día.
            DateTime primerFin = apertura.AddMinutes(duracionMinutos);

            if (!EsHorarioValido(apertura, primerFin, duracionMinutos, horario))
            {
                return disponibles;
            }

            List<Tuple<DateTime, int>> ocupados =
                new List<Tuple<DateTime, int>>();

            using (SqlConnection conexion = ConexionDatos.CrearConexion())
            {
                string consulta = @"
            SELECT t.FechaHora, s.DuracionMinutos
            FROM dbo.Turnos t
            INNER JOIN dbo.Servicios s ON t.ServicioId = s.Id AND t.BarberiaId = s.BarberiaId
            WHERE t.BarberiaId = @BarberiaId AND t.BarberoId = @BarberoId
              AND t.FechaHora >= @Inicio
              AND t.FechaHora < @Fin
              AND t.Estado IN ('Confirmado', 'Atendido')";

                using (SqlCommand comando = new SqlCommand(consulta, conexion))
                {
                    comando.Parameters.Add("@BarberoId", SqlDbType.Int).Value = barberoId;
                    comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                    comando.Parameters.Add("@Inicio", SqlDbType.DateTime2).Value = fecha.Date;
                    comando.Parameters.Add("@Fin", SqlDbType.DateTime2).Value = fecha.Date.AddDays(1);

                    conexion.Open();

                    const string sqlBarbero = @"
                        SELECT COUNT(*) FROM dbo.Barberos b
                        INNER JOIN dbo.Barberias local ON local.Id = b.BarberiaId AND local.Activo = 1
                        WHERE b.Id = @BarberoId AND b.BarberiaId = @BarberiaId AND b.Activo = 1;";
                    using (var validar = new SqlCommand(sqlBarbero, conexion))
                    {
                        validar.Parameters.Add("@BarberoId", SqlDbType.Int).Value = barberoId;
                        validar.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                        if ((int)validar.ExecuteScalar() != 1) return disponibles;
                    }

                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            ocupados.Add(Tuple.Create(
                                (DateTime)lector["FechaHora"],
                                (int)lector["DuracionMinutos"]));
                        }
                    }
                }
            }
          
            for (DateTime hora = apertura;
                 hora.AddMinutes(duracionMinutos) <= cierre;
                 hora = hora.AddMinutes(30))
            {
               
                if (hora <= HorarioTurnos.Ahora)
                    continue;

                DateTime finNuevoTurno = hora.AddMinutes(duracionMinutos);
                bool libre = true;

                foreach (var ocupado in ocupados)
                {
                    DateTime inicioOcupado = ocupado.Item1;
                    DateTime finOcupado =
                        inicioOcupado.AddMinutes(ocupado.Item2);

                    
                    if (hora < finOcupado &&
                        finNuevoTurno > inicioOcupado)
                    {
                        libre = false;
                        break;
                    }
                }

                if (libre)
                    disponibles.Add(hora);
            }

            return disponibles;
        }


        public bool GuardarTurno(int clienteId, int barberoId,
            int servicioId, DateTime fechaHora, int barberiaId)
        {
            if (barberiaId <= 0 || clienteId <= 0 || barberoId <= 0 || servicioId <= 0
                || fechaHora <= HorarioTurnos.Ahora)
                return false;

            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        if (!ParticipantesActivos(
                            conexion, transaccion, clienteId, barberoId, barberiaId))
                        {
                            transaccion.Rollback();
                            return false;
                        }

                        int duracion = ObtenerDuracionServicioActivo(
                            conexion, transaccion, servicioId, barberiaId);
                        DateTime fin = fechaHora.AddMinutes(duracion);

                        if (!EsHorarioValido(fechaHora, fin, duracion, LeerHorario(conexion, transaccion, barberiaId))
                            || ExisteSuperposicion(conexion, transaccion,
                                0, barberoId, fechaHora, fin, barberiaId))
                        {
                            transaccion.Rollback();
                            return false;
                        }

                        if (!InsertarTurno(conexion, transaccion,
                            clienteId, barberoId, servicioId, fechaHora, barberiaId))
                        {
                            transaccion.Rollback();
                            return false;
                        }

                        transaccion.Commit();
                        return true;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        // Duración del servicio: cero significa que ya no existe o está inactivo.
        private int ObtenerDuracionServicioActivo(
            SqlConnection conexion, SqlTransaction transaccion, int servicioId, int barberiaId)
        {
            const string sql = @"
                SELECT DuracionMinutos FROM dbo.Servicios
                WHERE Id = @ServicioId
                  AND BarberiaId = @BarberiaId
                  AND Activo = 1;";

            using (var comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@ServicioId", SqlDbType.Int).Value = servicioId;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                object resultado = comando.ExecuteScalar();
                return resultado == null ? 0 : Convert.ToInt32(resultado);
            }
        }

        // Solo escribe la reserva; el método principal decide si confirma la transacción.
        private bool InsertarTurno(
            SqlConnection conexion, SqlTransaction transaccion,
            int clienteId, int barberoId, int servicioId, DateTime fechaHora, int barberiaId)
        {
            const string sql = @"
                INSERT INTO dbo.Turnos
                    (BarberiaId, ClienteId, BarberoId, ServicioId, FechaHora, Estado)
                VALUES
                    (@BarberiaId, @ClienteId, @BarberoId, @ServicioId, @FechaHora, 'Confirmado');";

            using (var comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@ClienteId", SqlDbType.Int).Value = clienteId;
                comando.Parameters.Add("@BarberoId", SqlDbType.Int).Value = barberoId;
                comando.Parameters.Add("@ServicioId", SqlDbType.Int).Value = servicioId;
                comando.Parameters.Add("@FechaHora", SqlDbType.DateTime2).Value = fechaHora;
                return comando.ExecuteNonQuery() == 1;
            }
        }

        // La barbería debe estar activa y ambos participantes deben pertenecer a ella.
        // Los bloqueos se conservan hasta confirmar o deshacer la reserva.
        private bool ParticipantesActivos(
            SqlConnection conexion, SqlTransaction transaccion,
            int clienteId, int barberoId, int barberiaId)
        {
            const string sql = @"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.Barberias WITH (HOLDLOCK)
                    WHERE Id = @BarberiaId AND Activo = 1
                ) AND EXISTS (
                    SELECT 1 FROM dbo.Clientes WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @ClienteId AND BarberiaId = @BarberiaId AND Activo = 1
                ) AND EXISTS (
                    SELECT 1 FROM dbo.Barberos WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @BarberoId AND BarberiaId = @BarberiaId AND Activo = 1
                ) THEN 1 ELSE 0 END;";

            using (var comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@ClienteId", SqlDbType.Int).Value = clienteId;
                comando.Parameters.Add("@BarberoId", SqlDbType.Int).Value = barberoId;
                return (int)comando.ExecuteScalar() == 1;
            }
        }

        public List<Turno> ListarTurnosPorFecha(DateTime fecha, int barberiaId)
        {
            if (barberiaId <= 0)
                throw new ArgumentOutOfRangeException(nameof(barberiaId));

            List<Turno> turnos = new List<Turno>();

            using (SqlConnection conexion = ConexionDatos.CrearConexion())
            {
                string consulta = @"
            SELECT
                t.Id,
                t.BarberiaId,
                t.FechaHora,
                t.Estado,
                c.Id AS ClienteId,
                c.Nombre AS ClienteNombre,
                c.Apellido AS ClienteApellido,
                b.Id AS BarberoId,
                b.Nombre AS BarberoNombre,
                b.Apellido AS BarberoApellido,
                s.Id AS ServicioId,
                s.Nombre AS ServicioNombre,
                s.DuracionMinutos
            FROM dbo.Turnos t
            INNER JOIN dbo.Clientes c ON t.ClienteId = c.Id AND t.BarberiaId = c.BarberiaId
            INNER JOIN dbo.Barberos b ON t.BarberoId = b.Id AND t.BarberiaId = b.BarberiaId
            INNER JOIN dbo.Servicios s ON t.ServicioId = s.Id AND t.BarberiaId = s.BarberiaId
            INNER JOIN dbo.Barberias local ON t.BarberiaId = local.Id AND local.Activo = 1
            WHERE t.BarberiaId = @BarberiaId
              AND t.FechaHora >= @Inicio
              AND t.FechaHora < @Fin
            ORDER BY t.FechaHora";

                using (SqlCommand comando =
                    new SqlCommand(consulta, conexion))
                {
                    comando.Parameters.Add("@BarberiaId", SqlDbType.Int)
                        .Value = barberiaId;

                    comando.Parameters.Add("@Inicio", SqlDbType.DateTime2)
                        .Value = fecha.Date;

                    comando.Parameters.Add("@Fin", SqlDbType.DateTime2)
                        .Value = fecha.Date.AddDays(1);

                    conexion.Open();

                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            Turno turno = new Turno();

                            turno.Id = (int)lector["Id"];
                            turno.BarberiaId = (int)lector["BarberiaId"];
                            turno.FechaHora = (DateTime)lector["FechaHora"];

                            turno.Cliente = new Cliente
                            {
                                Id = (int)lector["ClienteId"],
                                BarberiaId = turno.BarberiaId,
                                Nombre = lector["ClienteNombre"].ToString(),
                                Apellido = lector["ClienteApellido"].ToString()
                            };

                            turno.Barbero = new Barbero
                            {
                                Id = (int)lector["BarberoId"],
                                BarberiaId = turno.BarberiaId,
                                Nombre = lector["BarberoNombre"].ToString(),
                                Apellido = lector["BarberoApellido"].ToString()
                            };

                            turno.Servicio = new Servicio
                            {
                                Id = (int)lector["ServicioId"],
                                BarberiaId = turno.BarberiaId,
                                Nombre = lector["ServicioNombre"].ToString(),
                                DuracionMinutos =
                                    (int)lector["DuracionMinutos"]
                            };

                            turno.Estado = (EstadoTurno)Enum.Parse(
                                typeof(EstadoTurno),
                                lector["Estado"].ToString());

                            turnos.Add(turno);
                        }
                    }
                }
            }

            return turnos;
        }

        // El identificador del cliente lo obtiene la página de su sesión, nunca de la URL.
        public List<Turno> ListarPorCliente(int clienteId, int barberiaId)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            var turnos = new List<Turno>();
            if (clienteId <= 0)
                return turnos;

            const string sql = @"
                SELECT t.Id, t.BarberiaId, t.FechaHora, t.Estado, b.Id AS BarberoId,
                       b.Nombre AS BarberoNombre, b.Apellido AS BarberoApellido, b.FotoUrl AS BarberoFoto,
                       s.Id AS ServicioId, s.Nombre AS ServicioNombre, s.DuracionMinutos, s.Activo
                FROM dbo.Turnos t
                INNER JOIN dbo.Barberos b ON b.Id = t.BarberoId AND b.BarberiaId = t.BarberiaId
                INNER JOIN dbo.Servicios s ON s.Id = t.ServicioId AND s.BarberiaId = t.BarberiaId
                INNER JOIN dbo.Clientes c ON c.Id = t.ClienteId AND c.BarberiaId = t.BarberiaId AND c.Activo = 1
                INNER JOIN dbo.Barberias local ON local.Id = t.BarberiaId AND local.Activo = 1
                WHERE t.ClienteId = @ClienteId AND t.BarberiaId = @BarberiaId
                ORDER BY t.FechaHora DESC, t.Id DESC;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@ClienteId", SqlDbType.Int).Value = clienteId;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                        turnos.Add(LeerTurnoDelCliente(lector, clienteId));
                }
            }
            return turnos;
        }

        private Turno LeerTurnoDelCliente(SqlDataReader lector, int clienteId)
        {
            return new Turno
            {
                Id = (int)lector["Id"], FechaHora = (DateTime)lector["FechaHora"],
                BarberiaId = (int)lector["BarberiaId"],
                Estado = (EstadoTurno)Enum.Parse(typeof(EstadoTurno), (string)lector["Estado"]),
                Cliente = new Cliente { Id = clienteId, BarberiaId = (int)lector["BarberiaId"] },
                Barbero = new Barbero {
                    Id = (int)lector["BarberoId"], Nombre = (string)lector["BarberoNombre"],
                    BarberiaId = (int)lector["BarberiaId"],
                    Apellido = (string)lector["BarberoApellido"],
                    FotoUrl = lector["BarberoFoto"] as string ?? string.Empty
                },
                Servicio = new Servicio {
                    Id = (int)lector["ServicioId"], Nombre = (string)lector["ServicioNombre"],
                    BarberiaId = (int)lector["BarberiaId"],
                    DuracionMinutos = (int)lector["DuracionMinutos"], Activo = (bool)lector["Activo"]
                }
            };
        }

        public bool CancelarTurno(int turnoId, int barberiaId)
        {
            if (turnoId <= 0 || barberiaId <= 0)
                return false;

            using (SqlConnection conexion = ConexionDatos.CrearConexion())
            {
                string consulta = @"
            UPDATE dbo.Turnos
            SET Estado = 'Cancelado'
            WHERE Id = @TurnoId
              AND BarberiaId = @BarberiaId
              AND Estado = 'Confirmado'
              AND FechaHora > @Ahora
              AND EXISTS (
                  SELECT 1 FROM dbo.Barberias
                  WHERE Id = @BarberiaId AND Activo = 1
              )";

                using (SqlCommand comando = new SqlCommand(consulta, conexion))
                {
                    comando.Parameters.Add("@TurnoId", SqlDbType.Int).Value = turnoId;
                    comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;

                    conexion.Open();

                    comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = HorarioTurnos.Ahora;
                    return comando.ExecuteNonQuery() > 0;
                }
            }
        }



        // Registra si el cliente vino. El local lo indica la sesión del personal, nunca el formulario.
        // La condición de estado y hora se comprueba en SQL, en la misma operación que guarda.
        public bool RegistrarAsistencia(int turnoId, EstadoTurno asistencia, int barberiaId)
        {
            if (turnoId <= 0 || barberiaId <= 0 || !ReglasTurno.EsAsistencia(asistencia))
                return false;

            const string sql = @"
                UPDATE dbo.Turnos
                SET Estado = @Asistencia
                WHERE Id = @TurnoId
                  AND BarberiaId = @BarberiaId
                  AND Estado IN ('Confirmado', 'Atendido', 'NoAsistio')
                  AND FechaHora <= @Ahora
                  AND EXISTS (
                      SELECT 1 FROM dbo.Barberias
                      WHERE Id = @BarberiaId AND Activo = 1
                  );";

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Asistencia", SqlDbType.NVarChar, 20).Value = asistencia.ToString();
                comando.Parameters.Add("@TurnoId", SqlDbType.Int).Value = turnoId;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = HorarioTurnos.Ahora;
                conexion.Open();
                return comando.ExecuteNonQuery() == 1;
            }
        }

        // la busqueda de los datos necesarios para reprogramar una reserva.
        private bool BuscarTurnoParaReprogramar(
            SqlConnection conexion,
            SqlTransaction transaccion,
            int turnoId,
            int barberiaId,
            out int barberoId,
            out int duracion)
        {
            barberoId = 0;
            duracion = 0;

            const string sql = @"
        SELECT t.BarberoId, s.DuracionMinutos
        FROM dbo.Turnos t WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.Servicios s ON t.ServicioId = s.Id AND t.BarberiaId = s.BarberiaId
        INNER JOIN dbo.Barberias local ON t.BarberiaId = local.Id AND local.Activo = 1
        WHERE t.Id = @TurnoId
          AND t.BarberiaId = @BarberiaId
          AND t.Estado = 'Confirmado'
          AND t.FechaHora > @Ahora;";

            using (var comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@TurnoId", SqlDbType.Int).Value = turnoId;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@Ahora", SqlDbType.DateTime2).Value = HorarioTurnos.Ahora;

                using (var lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                    {
                        return false;
                    }

                    barberoId = (int)lector["BarberoId"];
                    duracion = (int)lector["DuracionMinutos"];

                    return true;
                }
            }
        }


        // duraciones y eso
        private bool EsHorarioValido(
            DateTime inicio, DateTime fin, int duracion, HorarioAtencionBarberia horario)
        {
            return horario != null && ReglasTurno.EsHorarioValido(inicio, fin, duracion, horario);
        }

        private HorarioAtencionBarberia LeerHorario(SqlConnection conexion, SqlTransaction tx, int barberiaId)
        {
            using (var q = new SqlCommand(BarberiaDatos.ConsultaPublica + " WHERE b.Id=@Local AND b.Activo=1;", conexion, tx))
            {
                q.Parameters.Add("@Local", SqlDbType.Int).Value=barberiaId;
                using (var lector=q.ExecuteReader()) return lector.Read() ? BarberiaDatos.LeerBarberia(lector).Horario : null;
            }
        }


        // para saber si el barbero esta ocupado 

        // Comprueba si otra reserva ocupa parte del horario solicitado.
        private bool ExisteSuperposicion(
            SqlConnection conexion,
            SqlTransaction transaccion,
            int turnoId,
            int barberoId,
            DateTime inicio,
            DateTime fin,
            int barberiaId)
        {
            const string sql = @"
        SELECT COUNT(*)
        FROM dbo.Turnos t WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.Servicios s ON t.ServicioId = s.Id AND t.BarberiaId = s.BarberiaId
        WHERE t.BarberiaId = @BarberiaId
          AND t.BarberoId = @BarberoId
          AND t.Id <> @TurnoId
          AND t.Estado IN ('Confirmado', 'Atendido')
          AND t.FechaHora < @Fin
          AND DATEADD(MINUTE, s.DuracionMinutos, t.FechaHora) > @Inicio;";

            using (var comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@BarberoId", SqlDbType.Int).Value = barberoId;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@TurnoId", SqlDbType.Int).Value = turnoId;
                comando.Parameters.Add("@Inicio", SqlDbType.DateTime2).Value = inicio;
                comando.Parameters.Add("@Fin", SqlDbType.DateTime2).Value = fin;

                return (int)comando.ExecuteScalar() > 0;
            }
        }


        // Actualiza la fecha y hora de una reserva confirmada.
        private bool ActualizarFechaHora(
            SqlConnection conexion,
            SqlTransaction transaccion,
            int turnoId,
            DateTime nuevaFechaHora,
            int barberiaId)
        {
            const string sql = @"
        UPDATE dbo.Turnos
        SET AgendaActualizadaUtc=CASE WHEN FechaHora<>@NuevaFechaHora THEN SYSUTCDATETIME() ELSE AgendaActualizadaUtc END,
            FechaHora = @NuevaFechaHora
        WHERE Id = @TurnoId
          AND BarberiaId = @BarberiaId
          AND Estado = 'Confirmado';";

            using (var comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@TurnoId", SqlDbType.Int).Value = turnoId;
                comando.Parameters.Add("@BarberiaId", SqlDbType.Int).Value = barberiaId;
                comando.Parameters.Add("@NuevaFechaHora", SqlDbType.DateTime2)
                    .Value = nuevaFechaHora;

                return comando.ExecuteNonQuery() == 1;
            }
        }



        /// metodo principal 
        /// Buscar el turno.
      //  Validar el horario.
       // Comprobar disponibilidad.
       // Actualizar la fecha.
//Confirmar la transacción si todo salió bien.
        public bool ReprogramarTurno(int turnoId, DateTime nuevaFechaHora, int barberiaId)
        {
            if (turnoId <= 0 || barberiaId <= 0 || nuevaFechaHora <= HorarioTurnos.Ahora)
                return false;

            using (SqlConnection conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();

                using (SqlTransaction transaccion =
                    conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {

                        int barberoId;
                        int duracion;

                        // Busca los datos del turno y cierra el lector antes de regresar.
                        bool encontrado = BuscarTurnoParaReprogramar(
                            conexion, transaccion, turnoId, barberiaId,
                            out barberoId, out duracion);

                        if (!encontrado)
                        {
                            transaccion.Rollback();
                            return false;
                        }


                        DateTime fin = nuevaFechaHora.AddMinutes(duracion);
                        if (!EsHorarioValido(nuevaFechaHora, fin, duracion, LeerHorario(conexion, transaccion, barberiaId)))
                        {
                            transaccion.Rollback();
                            return false;
                        }
                        // Si el barbero está ocupado, conserva la reserva original.
                        if (ExisteSuperposicion(
                            conexion, transaccion, turnoId,
                            barberoId, nuevaFechaHora, fin, barberiaId))
                        {
                            transaccion.Rollback();
                            return false;
                        }
                        // Intenta actualizar la reserva dentro de la misma transacción.
                        if (!ActualizarFechaHora(
                            conexion, transaccion, turnoId, nuevaFechaHora, barberiaId))
                        {
                            transaccion.Rollback();
                            return false;
                        }
                        transaccion.Commit();
                        return true;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
              
            }
        }

    }

}
