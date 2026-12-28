namespace Dominio
{
    // El identificador del local y los perfiles los decide el servidor.
    public sealed class AltaBarberia
    {
        public string Nombre { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string EmailAdministracion { get; set; } = string.Empty;
        public string HashAdministracion { get; set; } = string.Empty;
        public string EmailRecepcion { get; set; } = string.Empty;
        public string HashRecepcion { get; set; } = string.Empty;
    }
}
