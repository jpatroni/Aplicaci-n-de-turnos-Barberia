namespace Barberia.Api.Infraestructura;
    using Microsoft.Data.SqlClient;

    public class ConexionSql
    {
        private readonly string _cadena;

        public ConexionSql(IConfiguration configuracion)
        {
            var cadena = configuracion.GetConnectionString("BarberiaDB");

            if (string.IsNullOrWhiteSpace(cadena))
            {
                throw new InvalidOperationException(
                    "Falta configurar la conexión BarberiaDB.");
            }

            _cadena = cadena;
        }

    public SqlConnection CrearConexion()
    {
        return new SqlConnection(_cadena);
    }

}
