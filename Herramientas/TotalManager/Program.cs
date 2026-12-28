using System;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Datos;
using Dominio;
using Aplicación_de_turnos_Barberia.Seguridad;

internal static class Program
{
    private const string ServidorHosting = "sql5106.site4now.net";
    private const string BaseHosting = "db_ad2132_barberup";
    private const string UsuarioHosting = "db_ad2132_barberup_admin";

    [STAThread]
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
        if (args.Length > 2 || (args[0] != "--local" && args[0] != "--servidor" && args[0] != "--hosting" && args[0] != "--conexion-hosting")
            || (args[0] == "--conexion-hosting" && args.Length != 1))
        {
            Console.WriteLine("Uso: InicializarTotalManager.exe --local correo@ejemplo.com");
            Console.WriteLine("En un servidor: --servidor correo@ejemplo.com, con BARBERUP_DB_CONNECTION configurada.");
            Console.WriteLine("Para barberup.online: --hosting. Pide la contraseña de SQL de forma privada.");
            Console.WriteLine("Para preparar la conexión del pool sin crear cuentas: --conexion-hosting.");
            return 2;
        }
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("Abrí la herramienta en una consola para escribir la contraseña de forma privada.");
            return 2;
        }
        string conexionAnterior = Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        bool restaurarConexion = false;
        try
        {
            Console.Title = "BarberUP - Configurar TotalManager";
            if (args[0] == "--conexion-hosting")
            {
                CopiarConexionHosting();
                return 0;
            }
            if (args[0] == "--hosting")
            {
                string conexionHosting = PrepararConexionHosting(true);
                Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", conexionHosting);
                restaurarConexion = true;
            }
            string email;
            if (args.Length == 2) email = args[1].Trim();
            else { Console.Write("Tu correo para TotalManager: "); email = (Console.ReadLine() ?? "").Trim(); }
            if (!ReglasRegistro.EsEmailValido(email)) throw new ArgumentException("Ingresá un correo válido.");
            if (args[0] == "--local")
            {
                Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", "Server=.\\SQLEXPRESS;Database=BarberiaDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;");
                restaurarConexion = true;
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
        catch (SqlException ex) when (ex.Number == 51003 || ex.Number == 51004)
        { Console.Error.WriteLine("La base del hosting no tiene la actualización esperada. No se creó ninguna cuenta."); return 1; }
        catch (Exception) { Console.Error.WriteLine("No se pudo completar la configuración. Revisá la conexión y el esquema de la base."); return 1; }
        finally
        {
            if (restaurarConexion)
                Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", conexionAnterior);
        }
    }

    private static string PrepararConexionHosting(bool exigirPrimerTotalManager)
    {
        Console.WriteLine(exigirPrimerTotalManager
            ? "Primer TotalManager de barberup.online (HOSTING)."
            : "Preparar la conexión privada de barberup.online (HOSTING).");
        Console.WriteLine("Servidor SQL: " + ServidorHosting);
        Console.WriteLine("Base: " + BaseHosting);
        Console.WriteLine("Usuario SQL: " + UsuarioHosting);
        Console.WriteLine("La clave de SQL es la del hosting, la misma que usás en SSMS.");
        Console.WriteLine("Las contraseñas no se muestran ni se guardan en archivos.");
        Console.Write("Contraseña de SQL del hosting (Escape cancela): ");
        string cadena = CrearCadenaHosting(LeerClave());
        using (var conexion = new SqlConnection(cadena))
        {
            conexion.Open();
            using (var comando = new SqlCommand(@"IF DB_NAME()<>N'db_ad2132_barberup'
                    THROW 51003,'Base de hosting incorrecta.',1;
                IF NOT EXISTS(SELECT 1 FROM dbo.BarberUPMigraciones
                    WHERE Codigo=N'20261226_multitenant_v1')
                    THROW 51004,'Falta preparar el esquema del hosting.',1;
                IF @ExigirPrimero=1 AND EXISTS(SELECT 1 FROM dbo.Usuarios WHERE Perfil=4)
                    THROW 51001,'TotalManager ya está configurado.',1;", conexion))
            {
                comando.Parameters.Add("@ExigirPrimero", System.Data.SqlDbType.Bit).Value = exigirPrimerTotalManager;
                comando.ExecuteNonQuery();
            }
        }
        Console.WriteLine("Conexión comprobada. La base está actualizada.");
        if (exigirPrimerTotalManager)
        {
            Console.WriteLine("Falta el primer TotalManager.");
            Console.WriteLine("Ahora elegí el correo y la contraseña para ingresar a la web.");
        }
        return cadena;
    }

    private static void CopiarConexionHosting()
    {
        Console.Title = "BarberUP - Preparar conexión del hosting";
        Console.WriteLine("Solo comprueba la conexión con SQL. No crea cuentas ni modifica datos.");
        string cadena = PrepararConexionHosting(false);
        try { Clipboard.SetDataObject(PrepararDatosPortapapeles(cadena), true, 5, 200); }
        catch (System.Runtime.InteropServices.ExternalException)
        { throw new ArgumentException("Windows no permitió copiar la conexión. Volvé a abrir la herramienta e intentá de nuevo."); }
        Console.WriteLine("CONEXIÓN COPIADA. No se imprime ni se guarda en un archivo.");
        Console.WriteLine("Pegala únicamente en el campo Valor de BARBERUP_DB_CONNECTION del panel de SmarterASP.");
        Console.WriteLine("No la pegues en el chat ni la incluyas en una captura.");
        Console.WriteLine("La herramienta no cambia el pool: todavía falta guardar el valor en el panel.");
    }

    private static DataObject PrepararDatosPortapapeles(string cadena)
    {
        var datos = new DataObject();
        datos.SetText(cadena, TextDataFormat.UnicodeText);
        // DWORD cero: excluir del historial de Windows y de Cloud Clipboard.
        datos.SetData("CanIncludeInClipboardHistory", false, new MemoryStream(new byte[4]));
        datos.SetData("CanUploadToCloudClipboard", false, new MemoryStream(new byte[4]));
        return datos;
    }

    private static string CrearCadenaHosting(string claveSql)
    {
        if (string.IsNullOrEmpty(claveSql))
            throw new ArgumentException("No ingresaste la contraseña de SQL. No se creó ninguna cuenta.");
        return new SqlConnectionStringBuilder
        {
            DataSource = ServidorHosting,
            InitialCatalog = BaseHosting,
            UserID = UsuarioHosting,
            Password = claveSql,
            IntegratedSecurity = false,
            Encrypt = true,
            TrustServerCertificate = false,
            PersistSecurityInfo = false,
            Pooling = false,
            ConnectTimeout = 15,
            ApplicationName = "BarberUP-InicializarTotalManager"
        }.ConnectionString;
    }

    private static string LeerClave()
    {
        var texto = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo tecla = Console.ReadKey(true);
            if (tecla.Key == ConsoleKey.Enter) { Console.WriteLine(); return texto.ToString(); }
            if (tecla.Key == ConsoleKey.Escape)
            { Console.WriteLine(); throw new ArgumentException("Configuración cancelada."); }
            if (tecla.Key == ConsoleKey.Backspace) { if (texto.Length > 0) texto.Length--; }
            else if (!char.IsControl(tecla.KeyChar))
            {
                if (texto.Length >= 128) throw new ArgumentException("La contraseña admite hasta 128 caracteres.");
                texto.Append(tecla.KeyChar);
            }
        }
    }
}
