namespace Barberia.Api.Dtos
{
    public class ServicioRespuesta
    {
        public int Id { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public decimal Precio { get; set; }

        public int DuracionMinutos { get; set; }
    }
}