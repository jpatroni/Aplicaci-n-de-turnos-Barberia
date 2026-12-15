using System;
using Datos;

namespace Notificaciones
{
    public sealed class ServicioRecuperacion
    {
        private readonly ConfiguracionCorreo configuracion;
        private readonly RecuperacionContrasenaDatos datos;
        public ServicioRecuperacion(ConfiguracionCorreo configuracion, RecuperacionContrasenaDatos? datos=null)
        { this.configuracion=configuracion; this.datos=datos??new RecuperacionContrasenaDatos(); }

        public void Solicitar(string email,int? local,string origen,DateTime ahoraUtc)
        {
            byte[] nonce=CriptografiaRecuperacion.Nonce();
            string token=CriptografiaRecuperacion.Token(configuracion.ClaveRecuperacion,nonce);
            datos.Solicitar(email,local,CriptografiaRecuperacion.Origen(configuracion.ClaveRecuperacion,origen),
                nonce,CriptografiaRecuperacion.HashToken(token),ahoraUtc);
        }
        public void SolicitarDesdeTotalManager(int actor,int local,int usuario,string origen,DateTime ahoraUtc)
        {
            byte[] nonce=CriptografiaRecuperacion.Nonce();
            string token=CriptografiaRecuperacion.Token(configuracion.ClaveRecuperacion,nonce);
            datos.SolicitarDesdeTotalManager(actor,local,usuario,CriptografiaRecuperacion.Origen(configuracion.ClaveRecuperacion,origen),
                nonce,CriptografiaRecuperacion.HashToken(token),ahoraUtc);
        }
        public bool EsValida(Guid referencia,string token,DateTime ahoraUtc)
        {
            try { return datos.EsValida(referencia,CriptografiaRecuperacion.HashToken(token),ahoraUtc); }
            catch(ArgumentException) { return false; }
        }
        public bool Restablecer(Guid referencia,string token,string nuevoHash,DateTime ahoraUtc)
        {
            try { return datos.Restablecer(referencia,CriptografiaRecuperacion.HashToken(token),nuevoHash,ahoraUtc); }
            catch(ArgumentException) { return false; }
        }
    }
}
