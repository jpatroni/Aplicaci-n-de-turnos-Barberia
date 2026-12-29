using System;
using System.Globalization;
using System.Linq;

namespace Dominio
{
    public sealed class HorarioAtencionBarberia
    {
        public static HorarioAtencionBarberia Predeterminado { get; } = new HorarioAtencionBarberia(124, 540, 1260);
        public int Dias { get; }
        public int AperturaMinutos { get; }
        public int CierreMinutos { get; }
        public TimeSpan Apertura => TimeSpan.FromMinutes(AperturaMinutos);
        public TimeSpan Cierre => TimeSpan.FromMinutes(CierreMinutos);

        public HorarioAtencionBarberia(int dias, int aperturaMinutos, int cierreMinutos)
        {
            if (dias < 1 || dias > 127 || aperturaMinutos < 0 || cierreMinutos > 1410
                || aperturaMinutos >= cierreMinutos || aperturaMinutos % 30 != 0 || cierreMinutos % 30 != 0)
                throw new ArgumentException("Elegí al menos un día y un horario de apertura y cierre del mismo día, en intervalos de media hora.");
            Dias = dias; AperturaMinutos = aperturaMinutos; CierreMinutos = cierreMinutos;
        }

        public bool Atiende(DateTime fecha) => (Dias & (1 << (int)fecha.DayOfWeek)) != 0;

        public string Descripcion
        {
            get
            {
                var cultura = CultureInfo.GetCultureInfo("es-AR");
                var dias = Enumerable.Range(1, 7).Select(i => i % 7).Where(i => (Dias & (1 << i)) != 0).ToArray();
                string texto;
                if (dias.Length == 7) texto = "Todos los días";
                else if (dias.Length > 2 && dias.Zip(dias.Skip(1), (a, b) => (a + 1) % 7 == b).All(v => v))
                    texto = cultura.DateTimeFormat.GetDayName((DayOfWeek)dias.First()) + " a " + cultura.DateTimeFormat.GetDayName((DayOfWeek)dias.Last());
                else texto = string.Join(", ", dias.Select(i => cultura.DateTimeFormat.GetDayName((DayOfWeek)i)));
                return char.ToUpper(texto[0], cultura) + texto.Substring(1) + " · " + Apertura.ToString(@"hh\:mm") + " a " + Cierre.ToString(@"hh\:mm");
            }
        }
    }
}
