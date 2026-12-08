using Barberia.Api.Servicios;
using Barberia.Api.Infraestructura;
using Barberia.Api.Seguridad;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddProblemDetails(opciones =>
{
    opciones.CustomizeProblemDetails = contexto =>
    {
        if (contexto.ProblemDetails.Status == 500)
        {
            contexto.ProblemDetails.Title = "Ocurrió un error interno.";
            contexto.ProblemDetails.Detail =
                "No pudimos completar la solicitud. Intentá nuevamente más tarde.";
        }
    };
});

builder.Services.AddScoped<ConsultaUsuariosSql>();
builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();

builder.Services.AddScoped<
    IVerificadorContrasenas,
    VerificadorContrasenas>();

builder.Services.AddScoped<ICatalogoServicios, CatalogoServicios>();
builder.Services.AddScoped<ConexionSql>();
builder.Services.AddScoped<ConsultaServiciosSql>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AgregarSeguridadJwt(builder.Configuration);



var app = builder.Build();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
