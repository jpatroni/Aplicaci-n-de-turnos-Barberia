using Datos.Infraestructura;
using Dominio;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace Datos
{
    public class BarberiaDatos
    {
        public Barberia BuscarActivaPorId(int id)
        {
            if (id <= 0) return null;
            const string sql = @"
                SELECT Id, Nombre, Slug, Activo FROM dbo.Barberias
                WHERE Id = @Id AND Activo = 1 AND Slug IS NOT NULL;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                    return lector.Read() ? LeerBarberia(lector) : null;
            }
        }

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

                    return LeerBarberia(lector);
                }
            }
        }

        private static Barberia LeerBarberia(SqlDataReader lector)
        {
            return new Barberia
            {
                Id = (int)lector["Id"], Nombre = (string)lector["Nombre"],
                Slug = (string)lector["Slug"], Activo = (bool)lector["Activo"]
            };
        }
    }
}
