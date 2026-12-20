using System;
using System.Text;

namespace Dominio
{
    public static class ReglasPreferenciaWhatsApp
    {
        public const string VersionConsentimiento = "recordatorios-turnos-v1";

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
