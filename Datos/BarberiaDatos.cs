using Datos.Infraestructura;
using Dominio;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace Datos
{
    public class BarberiaDatos
    {
        // Solo devuelve datos publicos del local identificado por su enlace.
        public Barberia BuscarPublicaPorSlug(string slug)
        {
            if (string.IsNullOrEmpty(slug) || slug.Length > 80
                || !Regex.IsMatch(slug, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z"))
                return null;

            const string sql = @"
                SELECT Id, Nombre, Slug, Activo
                FROM dbo.Barberias
                WHERE Slug = @Slug AND Activo = 1;";

            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Slug", SqlDbType.NVarChar, 80).Value = slug;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                        return null;

                    return new Barberia
                    {
                        Id = (int)lector["Id"],
                        Nombre = (string)lector["Nombre"],
                        Slug = (string)lector["Slug"],
                        Activo = (bool)lector["Activo"]
                    };
                }
            }
        }
    }
}
