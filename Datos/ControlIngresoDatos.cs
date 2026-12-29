using BarberUP.Seguridad;
using Datos.Infraestructura;

namespace Datos
{
    public static class ControlIngresoDatos
    {
        public static ResultadoControlIngreso Reservar(string email, string origen)
        {
            return new ControlIntentosIngresoSql(ConexionDatos.CrearConexion).Reservar(email, origen);
        }
    }
}
