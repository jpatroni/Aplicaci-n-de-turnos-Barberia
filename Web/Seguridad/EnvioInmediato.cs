using System;
using System.Threading;
using System.Web.Hosting;
using Notificaciones;

namespace Aplicación_de_turnos_Barberia.Seguridad
{
    // Adelanta el envío de la cola de recuperación sin hacer esperar a la persona.
    // Si falla, el correo sigue en la cola y lo reintenta el programador cada cinco minutos.
    public static class EnvioInmediato
    {
        private static int pedido;
        private static int activo;

        // Se llama en todas las solicitudes, exista o no la cuenta: la respuesta no cambia ni espera al SMTP.
        public static void Iniciar()
        {
            if (string.Equals(ConfiguracionCorreo.LeerVariable("BARBERUP_MAIL_IMMEDIATE"), "false", StringComparison.OrdinalIgnoreCase))
                return;
            Interlocked.Exchange(ref pedido, 1);
            // Un solo trabajo por proceso; la reserva en SQL evita duplicados con el programador.
            if (Interlocked.CompareExchange(ref activo, 1, 0) != 0) return;
            try { HostingEnvironment.QueueBackgroundWorkItem(cancelar => Trabajar(cancelar)); }
            catch (InvalidOperationException) { Interlocked.Exchange(ref activo, 0); }
        }

        private static void Trabajar(CancellationToken cancelar)
        {
            do
            {
                try
                {
                    while (!cancelar.IsCancellationRequested && Interlocked.Exchange(ref pedido, 0) == 1)
                    {
                        var configuracion = ConfiguracionCorreo.Cargar();
                        new ProcesadorCorreos(configuracion, new EnviadorSmtp(configuracion, 10000))
                            .Procesar(3, () => !cancelar.IsCancellationRequested);
                    }
                }
                catch (Exception ex) when (!(ex is ThreadAbortException) && !(ex is OutOfMemoryException) && !(ex is AccessViolationException))
                {
                    // Sin detalles privados: el correo queda pendiente para el programador.
                    System.Diagnostics.Trace.TraceWarning("Envío inmediato no completado: " + ex.GetType().Name);
                }
                finally { Interlocked.Exchange(ref activo, 0); }
            }
            // Un pedido que llegó justo al terminar no espera al próximo ciclo.
            while (!cancelar.IsCancellationRequested && Volatile.Read(ref pedido) == 1
                && Interlocked.CompareExchange(ref activo, 1, 0) == 0);
        }
    }
}
