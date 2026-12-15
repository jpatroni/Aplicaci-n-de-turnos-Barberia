namespace Barberia.Api.Dtos
{
    public class IniciarSesionRespuesta
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public int Perfil { get; set; }
        public int? BarberiaId { get; set; }
        public string Token { get; set; } = string.Empty;
    }
}
