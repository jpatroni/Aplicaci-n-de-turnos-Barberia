namespace Barberia.Api.Seguridad;

// Una instancia por peticion. Solo la autorizacion establece el contexto validado.
public sealed class ContextoBarberia
{
    private int? _barberiaId;

    public int BarberiaId => _barberiaId
        ?? throw new InvalidOperationException("Falta un contexto de barbería autorizado.");

    internal void Establecer(int barberiaId)
    {
        if (barberiaId <= 0 || (_barberiaId.HasValue && _barberiaId != barberiaId))
            throw new InvalidOperationException("El contexto de barbería no es válido.");

        _barberiaId = barberiaId;
    }
}
