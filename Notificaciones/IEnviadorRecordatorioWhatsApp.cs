using System.Threading.Tasks;

namespace Notificaciones
{
    // Devuelve el ID de aceptación, no una confirmación de entrega al teléfono.
    public interface IEnviadorRecordatorioWhatsApp
    {
        int BarberiaId { get; }
        Task<string> EnviarAsync(string destinatario, string[] valores);
    }
}
