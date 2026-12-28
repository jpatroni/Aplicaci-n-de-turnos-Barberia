using System;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace BarberUP.Seguridad
{
    public interface IControlIntentosIngreso
    {
        ResultadoControlIngreso Reservar(string email, string origen);
    }

    public sealed class ResultadoControlIngreso
    {
        public bool Permitido { get; private set; }
        public int EsperaSegundos { get; private set; }

        public ResultadoControlIngreso(bool permitido, int esperaSegundos)
        {
            Permitido = permitido;
            EsperaSegundos = permitido ? 0 : Math.Max(1, esperaSegundos);
        }
    }

    // Compartido por Web Forms y API: la reserva ocurre antes de consultar la cuenta.
    public sealed class ControlIntentosIngresoSql : IControlIntentosIngreso
    {
        private readonly Func<DbConnection> crearConexion;
        private static readonly string consulta = LeerConsulta();

        public ControlIntentosIngresoSql(Func<DbConnection> crearConexion)
        {
            this.crearConexion = crearConexion ?? throw new ArgumentNullException(nameof(crearConexion));
        }

        public ResultadoControlIngreso Reservar(string email, string origen)
        {
            if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 254)
                throw new ArgumentException("El correo no es válido.", nameof(email));
            var correo = email.Trim().Normalize(NormalizationForm.FormC).ToUpperInvariant();
            using (var conexion = crearConexion())
            using (var comando = conexion.CreateCommand())
            {
                comando.CommandText = consulta;
                comando.CommandTimeout = 10;
                AgregarHuella(comando, "@Correo", Huella(correo));
                AgregarHuella(comando, "@Origen", Huella(NormalizarOrigen(origen)));
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                {
                    if (!lector.Read()) throw new InvalidOperationException("No se pudo controlar el ingreso.");
                    return new ResultadoControlIngreso(lector.GetBoolean(0), lector.GetInt32(1));
                }
            }
        }

        private static string NormalizarOrigen(string origen)
        {
            if (!IPAddress.TryParse(origen, out var direccion)) return "sin-origen";
            if (direccion.IsIPv4MappedToIPv6) direccion = direccion.MapToIPv4();
            return direccion.ToString();
        }

        private static byte[] Huella(string valor)
        {
            using (var sha = SHA256.Create()) return sha.ComputeHash(Encoding.UTF8.GetBytes(valor));
        }

        private static void AgregarHuella(DbCommand comando, string nombre, byte[] valor)
        {
            var parametro = comando.CreateParameter();
            parametro.ParameterName = nombre;
            parametro.DbType = DbType.Binary;
            parametro.Size = 32;
            parametro.Value = valor;
            comando.Parameters.Add(parametro);
        }

        private static string LeerConsulta()
        {
            using (var recurso = typeof(ControlIntentosIngresoSql).Assembly.GetManifestResourceStream(
                "BarberUP.Seguridad.ReservarIntentoIngreso.sql"))
            {
                if (recurso == null) throw new InvalidOperationException("Falta el control de ingreso.");
                using (var lector = new StreamReader(recurso)) return lector.ReadToEnd();
            }
        }
    }
}
