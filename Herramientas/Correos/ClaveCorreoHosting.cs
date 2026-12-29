using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Notificaciones;

internal static class ClaveCorreoHosting
{
    private static string CrearClave() => Convert.ToBase64String(CriptografiaRecuperacion.Nonce());

    private static DataObject PrepararDatos(string clave)
    {
        if (Convert.FromBase64String(clave).Length != 32)
            throw new InvalidOperationException("La clave interna no tiene el formato esperado.");
        var datos = new DataObject();
        datos.SetText(clave, TextDataFormat.UnicodeText);
        // DWORD cero: no incluir el contenido en el historial ni en Cloud Clipboard.
        datos.SetData("CanIncludeInClipboardHistory", false, new MemoryStream(new byte[4]));
        datos.SetData("CanUploadToCloudClipboard", false, new MemoryStream(new byte[4]));
        return datos;
    }

    public static void CopiarNueva()
    {
        Console.Title = "BarberUP - Preparar primera clave de correo del hosting";
        try { Clipboard.SetDataObject(PrepararDatos(CrearClave()), true, 5, 200); }
        catch (ExternalException)
        { throw new InvalidOperationException("Windows no permitio copiar la clave. Volve a abrir la herramienta e intenta otra vez."); }
        Console.WriteLine("CLAVE INTERNA COPIADA. No se muestra ni se guarda en archivos.");
        Console.WriteLine("Pegala directamente en Valor de BARBERUP_RESET_KEY en SmarterASP y guarda la variable.");
        Console.WriteLine("No incluyas el valor en el chat ni en capturas.");
        Console.WriteLine("Esta herramienta no cambia la configuracion local ni el hosting y no envia mensajes.");
        Console.WriteLine("Cada ejecucion genera otra clave: despues de guardarla, conserva la del hosting.");
    }

    public static void Comprobar()
    {
        string clave = CrearClave();
        var datos = PrepararDatos(clave);
        if (Convert.FromBase64String(datos.GetText(TextDataFormat.UnicodeText)).Length != 32
            || datos.GetText(TextDataFormat.UnicodeText) != clave)
            throw new InvalidOperationException("El texto preparado no conserva la clave.");
        foreach (string formato in new[] { "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" })
        {
            var marca = datos.GetData(formato, false) as MemoryStream;
            if (marca == null || marca.Length != 4 || marca.ToArray().Any(b => b != 0))
                throw new InvalidOperationException("Falta la exclusion del historial o de la nube.");
        }
        Console.WriteLine("Correcto: clave de 32 bytes y marcas privadas del portapapeles.");
        Console.WriteLine("La comprobacion no lee ni modifica el portapapeles de Windows, SQL o el hosting.");
    }
}
