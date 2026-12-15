using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Dominio;

namespace Aplicación_de_turnos_Barberia.Archivos
{
    public sealed class AlmacenFotosBarberos
    {
        public const int MaxBytes = 15 * 1024 * 1024;
        private readonly string raiz;

        public AlmacenFotosBarberos(string raizFisica)
        {
            if (string.IsNullOrWhiteSpace(raizFisica) || !Path.IsPathRooted(raizFisica))
                throw new ArgumentException("La carpeta de fotos debe ser absoluta.", nameof(raizFisica));
            raiz = Path.GetFullPath(raizFisica);
        }

        public FotoNueva Guardar(Stream entrada, long longitud, string nombreOriginal, int barberiaId)
        {
            if (barberiaId <= 0) throw new ArgumentOutOfRangeException(nameof(barberiaId));
            if (entrada == null || !entrada.CanRead) throw new ArgumentException("No se pudo leer la foto.");
            if (longitud <= 0 || longitud > MaxBytes)
                throw new ArgumentException("La foto debe pesar entre 1 byte y 15 MB.");
            string extension = Path.GetExtension(nombreOriginal ?? "").ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
                throw new ArgumentException("Solo se permiten imágenes JPG o PNG.");

            using (var copia = new MemoryStream())
            {
                CopiarConLimite(entrada, copia, longitud);
                copia.Position = 0;
                using (Bitmap limpia = Normalizar(copia, extension))
                {
                    string local = barberiaId.ToString(CultureInfo.InvariantCulture);
                    string nombre = Guid.NewGuid().ToString("N") + ".jpg";
                    string carpeta = Path.Combine(raiz, local);
                    Directory.CreateDirectory(carpeta);
                    string destino = Path.Combine(carpeta, nombre);
                    bool creada = false;
                    try
                    {
                        using (var archivo = new FileStream(destino, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            creada = true;
                            limpia.Save(archivo, ImageFormat.Jpeg);
                        }
                        return new FotoNueva(destino, "~/Imagenes/Barberos/" + local + "/" + nombre);
                    }
                    catch
                    {
                        if (creada) File.Delete(destino);
                        throw;
                    }
                }
            }
        }

        private static void CopiarConLimite(Stream origen, Stream destino, long longitud)
        {
            byte[] buffer = new byte[81920];
            int leidos, total = 0;
            while ((leidos = origen.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += leidos;
                if (total > MaxBytes) throw new ArgumentException("La foto supera los 15 MB.");
                destino.Write(buffer, 0, leidos);
            }
            if (total != longitud) throw new ArgumentException("La foto está incompleta. Volvé a seleccionarla.");
        }

        private static Bitmap Normalizar(Stream entrada, string extension)
        {
            try
            {
                using (Image imagen = Image.FromStream(entrada, false, true))
                {
                    bool png = imagen.RawFormat.Guid == ImageFormat.Png.Guid;
                    bool jpg = imagen.RawFormat.Guid == ImageFormat.Jpeg.Guid;
                    if ((!png && !jpg) || (extension == ".png" ? !png : !jpg))
                        throw new ArgumentException("El archivo no es una imagen JPG o PNG válida.");
                    if (imagen.Width > 8000 || imagen.Height > 8000 || (long)imagen.Width * imagen.Height > 24000000)
                        throw new ArgumentException("La imagen es demasiado grande. Elegí una foto de hasta 24 megapíxeles.");

                    Orientar(imagen);
                    double escala = Math.Min(1, 1600.0 / Math.Max(imagen.Width, imagen.Height));
                    var resultado = new Bitmap(Math.Max(1, (int)(imagen.Width * escala)),
                        Math.Max(1, (int)(imagen.Height * escala)), PixelFormat.Format24bppRgb);
                    try
                    {
                        using (Graphics dibujo = Graphics.FromImage(resultado))
                        {
                            dibujo.Clear(Color.White);
                            dibujo.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            dibujo.DrawImage(imagen, 0, 0, resultado.Width, resultado.Height);
                        }
                        return resultado;
                    }
                    catch { resultado.Dispose(); throw; }
                }
            }
            catch (ExternalException) { throw new ArgumentException("El archivo no es una imagen válida."); }
            catch (OutOfMemoryException) { throw new ArgumentException("No se pudo procesar la imagen. Elegí otra foto."); }
        }

        private static void Orientar(Image imagen)
        {
            if (Array.IndexOf(imagen.PropertyIdList, 0x112) < 0) return;
            byte[] valor = imagen.GetPropertyItem(0x112).Value;
            if (valor.Length < 2) return;
            var giros = new[] { RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipNone,
                RotateFlipType.RotateNoneFlipX, RotateFlipType.Rotate180FlipNone, RotateFlipType.Rotate180FlipX,
                RotateFlipType.Rotate90FlipX, RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate270FlipX,
                RotateFlipType.Rotate270FlipNone };
            int orientacion = BitConverter.ToUInt16(valor, 0);
            if (orientacion > 0 && orientacion < giros.Length) imagen.RotateFlip(giros[orientacion]);
        }

        public static string RutaParaMostrar(string ruta, int barberiaId, Func<string, bool> existe)
        {
            if (barberiaId <= 0 || !(RutasFotosBarberos.EsNuevaPropia(ruta, barberiaId)
                || RutasFotosBarberos.EsLegada(ruta))) return RutasFotosBarberos.Predeterminada;
            return existe(ruta) ? ruta : RutasFotosBarberos.Predeterminada;
        }
    }

    // Solo conserva el archivo después de confirmar la escritura en SQL.
    public sealed class FotoNueva : IDisposable
    {
        private readonly string archivoCreado;
        private bool confirmada;
        public string RutaVirtual { get; private set; }
        internal FotoNueva(string archivo, string rutaVirtual)
        {
            archivoCreado = archivo;
            RutaVirtual = rutaVirtual;
        }
        public void Confirmar() { confirmada = true; }
        public void Dispose() { if (!confirmada) File.Delete(archivoCreado); }
    }
}
