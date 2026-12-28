namespace Barberia.Api.Seguridad
{
    using System.ComponentModel.DataAnnotations;

    public class ConfiguracionJwt
    {
        [Required]
        public string Issuer { get; set; } = string.Empty;

        [Required]
        public string Audience { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int ExpirationMinutes { get; set; }

        [Required]
        public string SigningKey { get; set; } = string.Empty;

    }
}
