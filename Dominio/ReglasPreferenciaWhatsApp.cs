using System;
using System.Text;

namespace Dominio
{
    public static class ReglasPreferenciaWhatsApp
    {
        public const string VersionConsentimiento = "recordatorios-turnos-v1";

        public static string UnirTelefono(string prefijo, string numeroNacional)
        {
            if (!CodigosTelefonicosPais.Contiene(prefijo))
                throw new ArgumentException("Elegí un país de la lista.");
            string entrada = (numeroNacional ?? string.Empty).Trim();
            if (entrada.Length > 40) throw NumeroNacionalInvalido();
            var digitos = new StringBuilder();
            foreach (char caracter in entrada)
            {
                if (caracter >= '0' && caracter <= '9') digitos.Append(caracter);
                else if (caracter != ' ' && caracter != '-' && caracter != '(' && caracter != ')')
                    throw NumeroNacionalInvalido();
            }
            if (digitos.Length == 0) throw NumeroNacionalInvalido();
            // Argentina admite diez dígitos o un número existente con el 9 móvil explícito.
            // No agregar ni quitar ese 9: la prueba de Meta usa el destino autorizado exacto.
            if (prefijo == "54" && (digitos[0] == '0'
                || !(digitos.Length == 10 || (digitos.Length == 11 && digitos[0] == '9'))))
                throw new ArgumentException("Para Argentina, ingresá el código de área y el número sin el 0 inicial ni el 15. No repitas +54.");
            if (prefijo == "1" && digitos.Length != 10) throw NumeroNacionalInvalido();
            return NormalizarTelefono(prefijo + digitos);
        }

        private static ArgumentException NumeroNacionalInvalido()
        {
            return new ArgumentException("Ingresá el código de área y tu número, sin repetir el prefijo del país seleccionado.");
        }

        public static string NormalizarTelefono(string telefono)
        {
            string entrada = (telefono ?? string.Empty).Trim();
            if (entrada.Length > 40) throw TelefonoInvalido();

            var digitos = new StringBuilder();
            for (int i = 0; i < entrada.Length; i++)
            {
                char caracter = entrada[i];
                if (caracter >= '0' && caracter <= '9') digitos.Append(caracter);
                else if (caracter != ' ' && caracter != '-' && caracter != '(' && caracter != ')'
                    && !(caracter == '+' && i == 0)) throw TelefonoInvalido();
            }
            if (digitos.Length < 7 || digitos.Length > 15 || digitos[0] == '0')
                throw TelefonoInvalido();

            // No adivinar códigos de país ni agregar o quitar el 9 de Argentina.
            return digitos.ToString();
        }

        private static ArgumentException TelefonoInvalido()
        {
            return new ArgumentException("Ingresá tu WhatsApp con código de país, usando entre 7 y 15 dígitos.");
        }
    }
}
