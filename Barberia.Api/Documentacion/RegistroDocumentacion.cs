namespace Barberia.Api.Documentacion
{
    public static class RegistroDocumentacion
    {
        public static IServiceCollection AgregarDocumentacionApi(this IServiceCollection servicios)
        {
            servicios.AddOpenApi(opciones =>
            {
                opciones.AddDocumentTransformer<DocumentoApiTransformer>();
                opciones.AddOperationTransformer<OperacionApiTransformer>();
                opciones.AddSchemaTransformer<ReglasEsquemaTransformer>();
            });

            return servicios;
        }
    }
}
