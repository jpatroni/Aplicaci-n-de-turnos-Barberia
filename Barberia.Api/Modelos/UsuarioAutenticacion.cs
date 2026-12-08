namespace Barberia.Api.Modelos
{
    public class UsuarioAutenticacion
    {
        public int Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public int Perfil { get; set; }

        public string PasswordHash { get; set; } = string.Empty;
    }
}