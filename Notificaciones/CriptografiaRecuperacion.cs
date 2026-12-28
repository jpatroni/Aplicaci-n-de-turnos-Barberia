using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Notificaciones
{
    public static class CriptografiaRecuperacion
    {
        public static byte[] Nonce()
        {
            byte[] resultado=new byte[32]; using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(resultado); return resultado;
        }
        public static string Token(byte[] clave, byte[] nonce)
        {
            using(var hmac=new HMACSHA256(clave))
                return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes("BarberUP-reset-v1:"+Convert.ToBase64String(nonce)))).TrimEnd('=').Replace('+','-').Replace('/','_');
        }
        public static byte[] Origen(byte[] clave,string origen)
        { using(var hmac=new HMACSHA256(clave)) return hmac.ComputeHash(Encoding.UTF8.GetBytes("BarberUP-origen-v1:"+origen)); }
        public static byte[] HashToken(string token)
        {
            if(token==null || !Regex.IsMatch(token,@"\A[A-Za-z0-9_-]{43}\z")) throw new ArgumentException("El enlace no es válido o venció.");
            using(var sha=SHA256.Create()) return sha.ComputeHash(Encoding.ASCII.GetBytes(token));
        }
        public static bool Iguales(byte[] a,byte[] b)
        {
            if(a.Length!=b.Length) return false; int diferencia=0;
            for(int i=0;i<a.Length;i++) diferencia|=a[i]^b[i]; return diferencia==0;
        }
    }
}
