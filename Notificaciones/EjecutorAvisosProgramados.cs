using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Datos;

namespace Notificaciones
{
    public sealed class TareaAvisoProgramado
    {
        public string Nombre { get; }
        public Func<Func<bool>, Task<int>> Ejecutar { get; }
        public TareaAvisoProgramado(string nombre, Func<Func<bool>, Task<int>> ejecutar)
        {
            if (nombre == null || !Regex.IsMatch(nombre, @"\A(?:recuperacion|recordatorios|configuracion-whatsapp|whatsapp:[1-9][0-9]{0,9})\z"))
                throw new ArgumentException("El nombre de la tarea no es valido.");
            Nombre = nombre;
            Ejecutar = ejecutar ?? throw new ArgumentNullException(nameof(ejecutar));
        }
    }

    public sealed class ResultadoAvisosProgramados
    {
        public bool Omitido { get; internal set; }
        public int Aceptados { get; internal set; }
        public int Errores { get; internal set; }
    }

    public sealed class EjecutorAvisosProgramados
    {
        private readonly ProgramadorAvisosDatos datos;
        public EjecutorAvisosProgramados(ProgramadorAvisosDatos? datos = null)
        { this.datos = datos ?? new ProgramadorAvisosDatos(); }

        public async Task<ResultadoAvisosProgramados> EjecutarAsync(AutorizacionProgramadorAvisos autorizacion,
            IEnumerable<TareaAvisoProgramado> tareas, Func<bool>? continuar = null)
        {
            if (autorizacion == null) throw new ArgumentNullException(nameof(autorizacion));
            var lista = (tareas ?? throw new ArgumentNullException(nameof(tareas))).ToArray();
            if (lista.Length > 22 || lista.Any(t => t == null)
                || lista.Select(t => t.Nombre).Distinct(StringComparer.Ordinal).Count() != lista.Length)
                throw new ArgumentException("La lista de tareas no es valida.");
            var reloj = Stopwatch.StartNew();
            Func<bool> seguir = () => reloj.Elapsed < TimeSpan.FromSeconds(45) && (continuar == null || continuar());
            var inicio = datos.IntentarIniciar(autorizacion.HuellaFirma, autorizacion.VenceUtc);
            var resultado = new ResultadoAvisosProgramados { Omitido = !inicio.Permitido };
            if (!inicio.Permitido) return resultado;
            string ultima = inicio.UltimaTarea;
            try
            {
                int anterior = Array.FindIndex(lista, t => t.Nombre == ultima);
                for (int vuelta = 0; vuelta < lista.Length && seguir(); vuelta++)
                {
                    var tarea = lista[(anterior + 1 + vuelta) % lista.Length];
                    ultima = tarea.Nombre;
                    try { resultado.Aceptados += await tarea.Ejecutar(seguir).ConfigureAwait(false); }
                    catch (Exception ex) when (!(ex is ThreadAbortException) && !(ex is OutOfMemoryException) && !(ex is AccessViolationException))
                    {
                        // Solo se conserva un estado agregado. No registrar mensajes privados del transporte.
                        resultado.Errores++;
                    }
                }
                return resultado;
            }
            finally { datos.Finalizar(inicio.ReservaId, ultima, resultado.Errores != 0); }
        }
    }
}
