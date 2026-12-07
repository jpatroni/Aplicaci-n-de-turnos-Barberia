namespace Barberia.Api.Validaciones
{
    using System.ComponentModel.DataAnnotations;

    public class MayorQueCeroAttribute : ValidationAttribute
    {
        public MayorQueCeroAttribute()
        {
            ErrorMessage = "El valor debe ser mayor que cero.";
        }

        public override bool IsValid(object? value)
        {
            return value is decimal numero && numero > 0;
        }
    }
}
