using Microsoft.OpenApi.Models;
using PruebaTecnica.Api.DTOs;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PruebaTecnica.Api.OpenApi;

/// <summary>
/// Documenta las restricciones de propiedades adicionales
/// en los DTOs de entrada.
/// </summary>
public sealed class StrictRequestSchemaFilter : ISchemaFilter
{
    public void Apply(
        OpenApiSchema schema,
        SchemaFilterContext context)
    {
        if (context.Type == typeof(CrearDatoRequest) ||
            context.Type == typeof(ActualizarDescripcionRequest))
        {
            schema.AdditionalPropertiesAllowed = false;
        }

        if (context.Type == typeof(ActualizarDescripcionRequest))
        {
            schema.Required.Add("descripcion");

            if (schema.Properties.TryGetValue(
                "descripcion",
                out var descripcion))
            {
                descripcion.Nullable = true;
                descripcion.MaxLength = 320;
            }
        }
    }
}