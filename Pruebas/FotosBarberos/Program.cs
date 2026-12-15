using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Aplicación_de_turnos_Barberia.Archivos;
using Datos;
using Dominio;

internal static class Program
{
    private static int comprobaciones;
    private static string raiz;

    private static int Main()
    {
        string marca = Guid.NewGuid().ToString("N").Substring(0, 12);
        raiz = Path.Combine(Path.GetTempPath(), "BarberUP_Fotos_Test_" + marca);
        Directory.CreateDirectory(raiz);
        try
        {
            ProbarRutas();
            ProbarArchivos();
            ProbarSql(marca);
            Console.WriteLine("Comprobaciones=" + comprobaciones);
            Console.WriteLine("Resultado=Correcto");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message);
            return 1;
        }
        finally
        {
            string destino = Path.GetFullPath(raiz);
            string prefijo = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!destino.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)
                || Path.GetFileName(destino) != "BarberUP_Fotos_Test_" + marca)
                throw new InvalidOperationException("Carpeta temporal inesperada; no se elimina.");
            Directory.Delete(destino, true);
            Console.WriteLine("Carpeta temporal eliminada.");
        }
    }

    private static void Verificar(bool condicion, string nombre)
    {
        if (!condicion) throw new InvalidOperationException(nombre);
        comprobaciones++;
        Console.WriteLine("OK: " + nombre);
    }

    private static void Rechaza(Action accion, string nombre)
    {
        try { accion(); }
        catch (ArgumentException) { Verificar(true, nombre); return; }
        throw new InvalidOperationException("Se aceptó: " + nombre);
    }

    private static string Nueva(int local) => "~/Imagenes/Barberos/" + local + "/" + new string('a', 32) + ".jpg";
    private static string Fisica(string ruta) => Path.Combine(raiz, ruta.Substring("~/Imagenes/Barberos/".Length).Replace('/', Path.DirectorySeparatorChar));

    private static void ProbarRutas()
    {
        Verificar(RutasFotosBarberos.EsNuevaPropia(Nueva(1), 1), "Ruta propia aceptada");
        foreach (string ruta in new[] { Nueva(2), "~/Imagenes/Barberos/1/../2/foto.jpg", "~/Imagenes/Barberos/1/%2e%2e/foto.jpg",
            "https://example.test/foto.jpg", "//example.test/foto.jpg", "~/Web.config", "C:\\privado.jpg",
            "~/Imagenes/Barberos/foto.jpg?archivo=1", "~/Imagenes/Barberos/foto.jpg\n", "~/Imagenes/Barberos/1/foto.svg" })
        {
            int mapeos = 0;
            string resultado = AlmacenFotosBarberos.RutaParaMostrar(ruta, 1, _ => { mapeos++; return true; });
            Verificar(resultado == RutasFotosBarberos.Predeterminada && mapeos == 0, "Ruta ajena o manipulada rechazada: " + ruta.Replace("\n", "\\n"));
        }
        Verificar(AlmacenFotosBarberos.RutaParaMostrar(Nueva(1), 1, _ => false) == RutasFotosBarberos.Predeterminada, "Archivo inexistente usa imagen predeterminada");
        Verificar(AlmacenFotosBarberos.RutaParaMostrar("~/Imagenes/Barberos/antigua.jpg", 1, _ => true).EndsWith("antigua.jpg"), "Compatibilidad con foto pública anterior");
        Verificar(!RutasFotosBarberos.PermiteAsignacionNueva("~/Imagenes/Barberos/antigua.jpg", 1), "Una foto anterior no se asigna libremente a otro barbero");
        Verificar(!RutasFotosBarberos.EsNuevaPropia(Nueva(1), 0), "Falta de local rechazada");
    }

    private static byte[] Imagen(ImageFormat formato, int ancho = 80, int alto = 60)
    {
        using (var bitmap = new Bitmap(ancho, alto))
        using (var dibujo = Graphics.FromImage(bitmap))
        using (var flujo = new MemoryStream())
        {
            dibujo.Clear(Color.Goldenrod);
            bitmap.Save(flujo, formato);
            return flujo.ToArray();
        }
    }

    private static byte[] ConExif(byte[] jpg)
    {
        byte[] autor = Encoding.ASCII.GetBytes("BarberUP-metadato-privado\0");
        using (var carga = new MemoryStream())
        using (var escritor = new BinaryWriter(carga))
        {
            escritor.Write(Encoding.ASCII.GetBytes("Exif\0\0II"));
            escritor.Write((ushort)42); escritor.Write((uint)8); escritor.Write((ushort)1);
            escritor.Write((ushort)0x13b); escritor.Write((ushort)2); escritor.Write((uint)autor.Length);
            escritor.Write((uint)26); escritor.Write((uint)0); escritor.Write(autor);
            byte[] exif = carga.ToArray();
            using (var resultado = new MemoryStream())
            {
                resultado.Write(jpg, 0, 2);
                resultado.WriteByte(0xff); resultado.WriteByte(0xe1);
                resultado.WriteByte((byte)((exif.Length + 2) >> 8)); resultado.WriteByte((byte)(exif.Length + 2));
                resultado.Write(exif, 0, exif.Length); resultado.Write(jpg, 2, jpg.Length - 2);
                return resultado.ToArray();
            }
        }
    }

    private static FotoNueva Guardar(byte[] bytes, string nombre = "foto.jpg", int local = 1, long? longitud = null)
    {
        using (var flujo = new MemoryStream(bytes))
            return new AlmacenFotosBarberos(raiz).Guardar(flujo, longitud ?? bytes.Length, nombre, local);
    }

    private static void ProbarArchivos()
    {
        byte[] exif = ConExif(Imagen(ImageFormat.Jpeg, 2000, 1200));
        using (var origen = new MemoryStream(exif))
        using (var imagen = Image.FromStream(origen))
            Verificar(imagen.PropertyIdList.Contains(0x13b), "La imagen de entrada contiene EXIF de prueba");
        string creada;
        using (FotoNueva foto = Guardar(exif, "../../web.config.jpg"))
        {
            creada = Fisica(foto.RutaVirtual);
            Verificar(RutasFotosBarberos.EsNuevaPropia(foto.RutaVirtual, 1) && File.Exists(creada), "Nombre original ignorado y archivo separado por local");
            using (var imagen = Image.FromFile(creada))
                Verificar(imagen.Width <= 1600 && imagen.Height <= 1600
                    && !imagen.PropertyIdList.Contains(0x13b), "Imagen reducida y EXIF eliminado");
            Verificar(!Encoding.ASCII.GetString(File.ReadAllBytes(creada)).Contains("BarberUP-metadato-privado"), "Metadato privado ausente del archivo final");
        }
        Verificar(!File.Exists(creada), "Archivo descartado al no confirmar SQL");
        using (FotoNueva foto = Guardar(Imagen(ImageFormat.Png), "foto.png", 2))
        {
            creada = Fisica(foto.RutaVirtual); foto.Confirmar();
            using (var imagen = Image.FromFile(creada))
                Verificar(imagen.RawFormat.Guid == ImageFormat.Jpeg.Guid, "PNG convertido a JPG normalizado");
        }
        Verificar(File.Exists(creada), "Una foto confirmada se conserva");
        byte[] jpg = Imagen(ImageFormat.Jpeg);
        Rechaza(() => Guardar(jpg, "foto.aspx"), "Extensión ejecutable rechazada");
        Rechaza(() => Guardar(jpg, "foto.png"), "Extensión y contenido incompatibles rechazados");
        Rechaza(() => Guardar(Encoding.UTF8.GetBytes("<svg>archivo falso</svg>")), "Contenido falso rechazado");
        Rechaza(() => Guardar(new byte[] { 0xff, 0xd8, 0xff, 1, 2, 3, 4, 5 }), "Una firma JPEG aislada no alcanza");
        Rechaza(() => Guardar(new byte[0]), "Archivo vacío rechazado");
        Rechaza(() => Guardar(jpg, longitud: AlmacenFotosBarberos.MaxBytes + 1L), "Tamaño declarado excesivo rechazado");
        Rechaza(() => Guardar(new byte[AlmacenFotosBarberos.MaxBytes + 1], longitud: 1), "Tamaño real excesivo rechazado");
        Rechaza(() => Guardar(jpg, longitud: 1), "Longitud incoherente rechazada");
        Rechaza(() => Guardar(jpg, local: 0), "Carga sin barbería rechazada");
        Rechaza(() => Guardar(Imagen(ImageFormat.Png, 8100, 1), "ancha.png"), "Dimensiones excesivas rechazadas");
    }

    private static void ProbarSql(string marca)
    {
        string nombre = "BarberUP_Fotos_Test_" + marca;
        if (!Regex.IsMatch(nombre, @"\ABarberUP_Fotos_Test_[a-f0-9]{12}\z")) throw new InvalidOperationException("Base inválida");
        string maestra = "Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
        string anterior = Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        bool creada = false;
        using (var conexion = new SqlConnection(maestra))
        {
            conexion.Open();
            try
            {
                Ejecutar(conexion, "CREATE DATABASE [" + nombre + "];"); creada = true;
                string cadena = new SqlConnectionStringBuilder(maestra) { InitialCatalog = nombre }.ConnectionString;
                Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", cadena);
                using (var prueba = new SqlConnection(cadena))
                {
                    prueba.Open();
                    Ejecutar(prueba, @"CREATE TABLE dbo.Barberias(Id INT PRIMARY KEY, Activo BIT NOT NULL);
CREATE TABLE dbo.Barberos(Id INT IDENTITY PRIMARY KEY, BarberiaId INT NOT NULL REFERENCES dbo.Barberias(Id),
Nombre NVARCHAR(100) NOT NULL, Apellido NVARCHAR(100) NOT NULL, Especialidad NVARCHAR(100), Descripcion NVARCHAR(MAX), FotoUrl NVARCHAR(500), Activo BIT NOT NULL);
INSERT dbo.Barberias VALUES(1,1),(2,1);
INSERT dbo.Barberos(BarberiaId,Nombre,Apellido,FotoUrl,Activo) VALUES
(1,N'A',N'Prueba',N'~/Imagenes/Barberos/a-legada.jpg',1),(2,N'B',N'Prueba',N'~/Imagenes/Barberos/b-legada.jpg',1);");
                    var datos = new BarberoDatos();
                    Barbero a = datos.BuscarPorId(1, 1);
                    a.Nombre = "A editado";
                    Verificar(datos.Modificacion(a), "SQL conserva la foto anterior al editar datos propios");
                    a.FotoUrl = "~/Imagenes/Barberos/b-legada.jpg";
                    Verificar(!datos.Modificacion(a), "SQL rechaza sustituir la foto anterior por una ajena");
                    a.FotoUrl = Nueva(2);
                    Rechaza(() => datos.Modificacion(a), "SQL rechaza foto de la carpeta de otro local");
                    a.FotoUrl = Nueva(1); a.Id = 2;
                    Verificar(!datos.Modificacion(a), "SQL no modifica un ID de barbero de otro local");
                    a.Id = 1;
                    Verificar(datos.Modificacion(a), "SQL permite la nueva foto propia");
                    Barbero b = datos.BuscarPorId(2, 2);
                    Verificar(b.Nombre == "B" && b.FotoUrl.EndsWith("b-legada.jpg"), "Los intentos cruzados conservan el barbero B");
                    a.Id = 0; a.Nombre = "Nuevo"; a.FotoUrl = "~/Imagenes/Barberos/b-legada.jpg";
                    Rechaza(() => datos.Alta(a), "El alta no reutiliza una ruta anterior enviada por el cliente");
                    a.FotoUrl = "";
                    Verificar(datos.Alta(a), "Alta propia sin foto válida");
                    string descartada;
                    using (FotoNueva foto = Guardar(Imagen(ImageFormat.Jpeg)))
                    {
                        descartada = Fisica(foto.RutaVirtual); a.Id = 2; a.FotoUrl = foto.RutaVirtual;
                        Verificar(!datos.Modificacion(a), "El guardado ajeno falla después de preparar una foto");
                    }
                    Verificar(!File.Exists(descartada), "Un guardado SQL rechazado no deja la foto huérfana");
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION", anterior);
                if (creada)
                {
                    SqlConnection.ClearAllPools();
                    Ejecutar(conexion, "ALTER DATABASE [" + nombre + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + nombre + "];");
                    using (var comprobar = new SqlCommand("SELECT DB_ID(@Nombre)", conexion))
                    {
                        comprobar.Parameters.AddWithValue("@Nombre", nombre);
                        Verificar(comprobar.ExecuteScalar() == DBNull.Value, "Base SQL temporal eliminada");
                    }
                }
            }
        }
    }

    private static void Ejecutar(SqlConnection conexion, string sql)
    {
        using (var comando = new SqlCommand(sql, conexion)) comando.ExecuteNonQuery();
    }
}
