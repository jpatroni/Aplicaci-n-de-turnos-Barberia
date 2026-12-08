namespace Barberia.Api.Seguridad
{
    public interface IVerificadorContrasenas
    {
        bool Verificar(string contrasena, string hashGuardado);
    }
}