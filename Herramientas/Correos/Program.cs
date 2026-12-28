using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using Notificaciones;

internal static class Program
{
    private const string ConexionLocal = "Server=.\\SQLEXPRESS;Database=BarberiaDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "preparar-clave-hosting") { ClaveCorreoHosting.CopiarNueva(); return 0; }
            if (args.Length == 1 && args[0] == "comprobar-clave-hosting") { ClaveCorreoHosting.Comprobar(); return 0; }
            if (args.Length == 1 && args[0] == "configurar") { Configurar(); return 0; }
            if (args.Length != 2 || (args[0] != "procesar" && args[0] != "escuchar" && args[0] != "recordatorios")
                || (args[1] != "--local" && args[1] != "--servidor"))
            {
                Console.WriteLine("Uso: BarberUP.Correos configurar");
                Console.WriteLine("     BarberUP.Correos procesar --local|--servidor");
                Console.WriteLine("     BarberUP.Correos escuchar --local|--servidor");
                Console.WriteLine("     BarberUP.Correos recordatorios --local|--servidor");
                return 2;
            }
            if (args[1] == "--local") Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", ConexionLocal);
            else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION")))
                throw new ConfigurationErrorsException("Falta la conexión del servidor.");
            var configuracion = ConfiguracionCorreo.Cargar();
            bool recordatorios = args[0] == "recordatorios";
            Func<int> procesar = recordatorios
                ? () => new ProcesadorRecordatorios(configuracion).Procesar()
                : () => new ProcesadorCorreos(configuracion).Procesar();
            bool salir = false;
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; salir = true; };
            Console.WriteLine(args[1] == "--local" ? "Procesador de correos: base LOCAL." : "Procesador de correos: conexión del servidor.");
            do
            {
                Console.WriteLine((recordatorios ? "Recordatorios aceptados por SMTP: " : "Correos aceptados por SMTP: ") + procesar());
                if (args[0] == "procesar") break;
                for (int i = 0; i < 30 && !salir; i++) Thread.Sleep(1000);
            } while (!salir);
            return 0;
        }
        catch (MailKit.Security.AuthenticationException)
        {
            Console.Error.WriteLine("Hostinger rechazó el acceso a la casilla. Esta configuración no se guardó.");
            Console.Error.WriteLine("Comprobá que podés ingresar en mail.hostinger.com con el correo completo y la contraseña de esa casilla.");
            Console.Error.WriteLine("Después volvé a abrir ConfigurarCorreo.cmd para intentarlo de nuevo.");
            return 1;
        }
        catch (Exception ex)
        {
            // Los detalles SMTP pueden contener datos privados: no se vuelcan a la consola.
            Console.Error.WriteLine("No se completó la operación (" + ex.GetType().Name + "). Revisá la configuración y la conexión.");
            return 1;
        }
    }

    private static void Configurar()
    {
        Console.WriteLine("Configuración privada de correo para este usuario de Windows.");
        Console.WriteLine("Se comprobará el acceso a la casilla sin enviar mensajes.");
        var valores = new Dictionary<string, string>
        {
            ["BARBERUP_MAIL_ENABLED"] = "true",
            ["BARBERUP_MAIL_HOST"] = "smtp.hostinger.com",
            ["BARBERUP_MAIL_PORT"] = "465",
            ["BARBERUP_MAIL_FROM"] = Pedir("Casilla", "barberup.consultas@barberup.online"),
            ["BARBERUP_PUBLIC_URL"] = Pedir("Dirección de la web (local para probar)", "http://localhost:62418/")
        };
        Console.Write("Contraseña de la casilla (no se muestra; Escape cancela): ");
        valores["BARBERUP_MAIL_PASSWORD"] = Secreto();
        string? existente = ConfiguracionCorreo.LeerVariable("BARBERUP_RESET_KEY");
        valores["BARBERUP_RESET_KEY"] = string.IsNullOrEmpty(existente)
            ? Convert.ToBase64String(CriptografiaRecuperacion.Nonce()) : existente!;
        var configuracion = ConfiguracionCorreo.Cargar(n => valores.TryGetValue(n, out var v) ? v : null);
        new EnviadorSmtp(configuracion).ProbarConexion();
        // Activar al final impide que otra petición lea una configuración incompleta.
        Environment.SetEnvironmentVariable("BARBERUP_MAIL_ENABLED", "false", EnvironmentVariableTarget.User);
        foreach (var par in valores.Where(p => p.Key != "BARBERUP_MAIL_ENABLED"))
            Environment.SetEnvironmentVariable(par.Key, par.Value, EnvironmentVariableTarget.User);
        Environment.SetEnvironmentVariable("BARBERUP_MAIL_ENABLED", "true", EnvironmentVariableTarget.User);
        Console.WriteLine("Acceso a la casilla verificado. Configuración guardada fuera del repositorio.");
        Console.WriteLine("Para enviar los pendientes locales, ejecutá: BarberUP.Correos escuchar --local");
        Console.WriteLine("No se modificó el hosting. No se enviaron correos durante esta comprobación.");
    }

    private static string Pedir(string titulo, string defecto)
    { Console.Write(titulo + " [" + defecto + "]: "); string? v = Console.ReadLine(); return string.IsNullOrWhiteSpace(v) ? defecto : v.Trim(); }
    private static string Secreto()
    {
        var texto = new System.Text.StringBuilder();
        while (true)
        {
            var tecla = Console.ReadKey(true);
            if (tecla.Key == ConsoleKey.Escape) throw new OperationCanceledException();
            if (tecla.Key == ConsoleKey.Enter) { Console.WriteLine(); return texto.ToString(); }
            if (tecla.Key == ConsoleKey.Backspace) { if (texto.Length > 0) texto.Length--; }
            else if (!char.IsControl(tecla.KeyChar) && texto.Length < 256) texto.Append(tecla.KeyChar);
        }
    }
}
