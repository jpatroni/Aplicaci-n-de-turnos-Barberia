using Datos.Infraestructura;
using Dominio;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace Datos
{
    public class BarberiaDatos
    {
        internal const string ConsultaPublica = @"SELECT b.Id,b.Nombre,b.Slug,b.Activo,
            COALESCE(c.Telefono,'') Telefono,COALESCE(c.WhatsApp,'') WhatsApp,COALESCE(c.Instagram,N'') Instagram,
            COALESCE(c.Dias,124) Dias,COALESCE(c.AperturaMinutos,540) AperturaMinutos,COALESCE(c.CierreMinutos,1260) CierreMinutos
            FROM dbo.Barberias b LEFT JOIN dbo.ConfiguracionBarberias c ON c.BarberiaId=b.Id ";
        public Barberia BuscarActivaPorId(int id)
        {
            if (id <= 0) return null;
            const string sql = ConsultaPublica + " WHERE b.Id=@Id AND b.Activo=1 AND b.Slug IS NOT NULL;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                    return lector.Read() ? LeerBarberia(lector) : null;
            }
        }

        // Con dos o mas locales activos devuelve null: nunca elige uno entre varios.
        public Barberia BuscarUnicaActiva()
        {
            const string sql = ConsultaPublica + @" WHERE b.Activo=1 AND b.Slug IS NOT NULL
                AND (SELECT COUNT(*) FROM dbo.Barberias WHERE Activo=1)=1;";
            using (var conexion = ConexionDatos.CrearConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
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

            const string sql = ConsultaPublica + " WHERE b.Slug=@Slug AND b.Activo=1;";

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

        internal static Barberia LeerBarberia(SqlDataReader lector)
        {
            return new Barberia
            {
                Id = (int)lector["Id"], Nombre = (string)lector["Nombre"],
                Slug = lector["Slug"] as string ?? "", Activo = (bool)lector["Activo"],
                Telefono=(string)lector["Telefono"],WhatsApp=(string)lector["WhatsApp"],Instagram=(string)lector["Instagram"],
                Horario=new HorarioAtencionBarberia((int)lector["Dias"],(int)lector["AperturaMinutos"],(int)lector["CierreMinutos"])
            };
        }
    }
}
