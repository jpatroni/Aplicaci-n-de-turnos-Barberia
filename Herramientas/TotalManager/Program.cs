using System;
using System.Data.SqlClient;
using System.Text;
using Datos;
using Dominio;
using Aplicación_de_turnos_Barberia.Seguridad;

internal static class Program
{
    private static int Main(string[] args)
    {
        int resultado = Ejecutar(args);
        if (!Console.IsInputRedirected && !Console.IsOutputRedirected)
        {
            Console.WriteLine("Presioná Enter para cerrar.");
            Console.ReadLine();
        }
        return resultado;
    }

    private static int Ejecutar(string[] args)
    {
        if (args.Length == 0) args = new[] { "--local" };
        if (args.Length > 2 || (args[0] != "--local" && args[0] != "--servidor"))
        {
            Console.WriteLine("Uso: InicializarTotalManager.exe --local correo@ejemplo.com");
            Console.WriteLine("En un servidor: --servidor correo@ejemplo.com, con BARBERUP_DB_CONNECTION configurada.");
            return 2;
        }
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("Abrí la herramienta en una consola para escribir la contraseña de forma privada.");
            return 2;
        }
        try
        {
            Console.Title = "BarberUP - Configurar TotalManager";
            string email;
            if (args.Length == 2) email = args[1].Trim();
            else { Console.Write("Tu correo para TotalManager: "); email = (Console.ReadLine() ?? "").Trim(); }
            if (!ReglasRegistro.EsEmailValido(email)) throw new ArgumentException("Ingresá un correo válido.");
            if (args[0] == "--local")
            {
                Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", "Server=.\\SQLEXPRESS;Database=BarberiaDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;");
                Console.WriteLine("Configuración del primer TotalManager en BarberiaDB LOCAL.");
            }
            else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION")))
                throw new ArgumentException("Primero configurá BARBERUP_DB_CONNECTION en el servidor.");
            Console.Write("Contraseña nueva (no se muestra): ");
            string clave = LeerClave();
            string error = ReglasRegistro.ValidarContrasena(clave);
            if (error.Length > 0) throw new ArgumentException(error);
            Console.Write("Repetí la contraseña: ");
            if (clave != LeerClave()) throw new ArgumentException("Las contraseñas no coinciden.");
            new InicializacionTotalManager().CrearPrimero(email, Contrasenas.GenerarHash(clave));
            Console.WriteLine("TotalManager creado. Ya podés ingresar a la web con ese correo y tu contraseña.");
            return 0;
        }
        catch (ArgumentException ex) { Console.Error.WriteLine(ex.Message); return 1; }
        catch (SqlException ex) when (ex.Number == 51001 || ex.Number == 51002)
        { Console.Error.WriteLine(ex.Message); return 1; }
        catch (Exception) { Console.Error.WriteLine("No se pudo completar la configuración. Revisá la conexión y el esquema de la base."); return 1; }
    }

    private static string LeerClave()
    {
        var texto = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo tecla = Console.ReadKey(true);
            if (tecla.Key == ConsoleKey.Enter) { Console.WriteLine(); return texto.ToString(); }
            if (tecla.Key == ConsoleKey.Backspace) { if (texto.Length > 0) texto.Length--; }
            else if (!char.IsControl(tecla.KeyChar))
            {
                if (texto.Length >= 128) throw new ArgumentException("La contraseña admite hasta 128 caracteres.");
                texto.Append(tecla.KeyChar);
            }
        }
    }
}
