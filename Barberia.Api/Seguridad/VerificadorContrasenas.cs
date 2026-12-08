namespace Barberia.Api.Seguridad
{
    using System.Security.Cryptography;

    public class VerificadorContrasenas : IVerificadorContrasenas
    {
        private const int Iteraciones = 600000;
        private const int TamanoSalt = 16;
        private const int TamanoHash = 32;

        public bool Verificar(string contrasena, string hashGuardado)
        {
            if (string.IsNullOrEmpty(contrasena)
                || string.IsNullOrEmpty(hashGuardado))
            {
                return false;
            }

            if (!IntentarLeerHash(hashGuardado, out var salt, out var hashEsperado))
            {
                return false;
            }

            byte[] hashCalculado = CalcularHash(contrasena, salt);

            return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
        }

        // Recupera los bytes del formato que ya utiliza la web.
        private bool IntentarLeerHash(
            string hashGuardado,
            out byte[] salt,
            out byte[] hashEsperado)
        {
            salt = Array.Empty<byte>();
            hashEsperado = Array.Empty<byte>();

            string[] partes = hashGuardado.Split('$');

            if (!TieneFormatoValido(partes))
            {
                return false;
            }

            try
            {
                salt = Convert.FromBase64String(partes[2]);
                hashEsperado = Convert.FromBase64String(partes[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            return salt.Length == TamanoSalt && hashEsperado.Length == TamanoHash;
        }

        private bool TieneFormatoValido(string[] partes)
        {
            return partes.Length == 4
                && partes[0] == "pbkdf2-sha256"
                && int.TryParse(partes[1], out int iteraciones)
                && iteraciones == Iteraciones;
        }

        private byte[] CalcularHash(string contrasena, byte[] salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                contrasena,
                salt,
                Iteraciones,
                HashAlgorithmName.SHA256,
                TamanoHash);
        }
    }
}
