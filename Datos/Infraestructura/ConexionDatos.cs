using System;
using System.Configuration;
using System.Data.SqlClient;

namespace Datos.Infraestructura
{
    internal static class ConexionDatos
    {
        private const string VariableConexion = "BARBERUP_DB_CONNECTION";

        // En el hosting usa la variable del pool; en desarrollo conserva Web.config.
        private static string ObtenerCadenaDeConexion()
        {
            string cadena = Environment.GetEnvironmentVariable(VariableConexion);
            if (string.IsNullOrWhiteSpace(cadena))
                cadena = ConfigurationManager.ConnectionStrings["BarberiaDB"]?.ConnectionString;

            if (string.IsNullOrWhiteSpace(cadena))
                throw new ConfigurationErrorsException(
                    "Falta configurar BARBERUP_DB_CONNECTION en el hosting o la conexión local BarberiaDB.");

            return cadena;
        }

        internal static SqlConnection CrearConexion()
        {
            try
            {
                return new SqlConnection(ObtenerCadenaDeConexion());
            }
            catch (ArgumentException)
            {
                // El mensaje original podría contener partes de una configuración sensible.
                throw new ConfigurationErrorsException(
                    "La conexión BarberiaDB no tiene un formato válido.");
            }
        }
    }
}
