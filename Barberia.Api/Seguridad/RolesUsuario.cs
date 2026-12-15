namespace Barberia.Api.Seguridad
{
    public static class RolesUsuario
    {
        public const string Cliente = "Cliente";
        public const string Administrador = "Administrador";
        public const string Recepcionista = "Recepcionista";
        public const string TotalManager = "TotalManager";

        public static string? Obtener(int perfil) => perfil switch
        {
            1 => Cliente,
            2 => Administrador,
            3 => Recepcionista,
            4 => TotalManager,
            _ => null
        };
    }
}
