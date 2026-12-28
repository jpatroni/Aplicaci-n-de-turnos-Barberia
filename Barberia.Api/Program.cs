using Barberia.Api.Servicios;
using Barberia.Api.Infraestructura;
using Barberia.Api.Seguridad;
using Barberia.Api.Documentacion;
using BarberUP.Seguridad;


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

builder.Services.AddScoped<IConsultaUsuarios, ConsultaUsuariosSql>();
builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();

builder.Services.AddScoped<
    IVerificadorContrasenas,
    VerificadorContrasenas>();

builder.Services.AddScoped<ICatalogoServicios, CatalogoServicios>();
builder.Services.AddScoped<ConexionSql>();
builder.Services.AddScoped<IControlIntentosIngreso>(servicios =>
    new ControlIntentosIngresoSql(servicios.GetRequiredService<ConexionSql>().CrearConexion));
builder.Services.AddScoped<ConsultaServiciosSql>();
builder.Services.AgregarDocumentacionApi();

builder.Services.AgregarSeguridadJwt(builder.Configuration);



var app = builder.Build();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    app.UseSwaggerUI(opciones =>
    {
        opciones.DocumentTitle = "Barbería API — Documentación";
        opciones.SwaggerEndpoint(
            "/openapi/v1.json",
            "Barbería API v1");
    });
}
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
