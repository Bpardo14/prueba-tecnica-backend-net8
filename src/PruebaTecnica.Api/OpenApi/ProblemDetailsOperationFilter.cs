using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PruebaTecnica.Api.OpenApi;

/// <summary>
/// Estandariza los tipos de contenido de las respuestas
/// de error documentadas en OpenAPI.
/// </summary>
public sealed class ProblemDetailsOperationFilter : IOperationFilter
{
    public void Apply(
        OpenApiOperation operation,
        OperationFilterContext context)
    {
        foreach (var response in operation.Responses)
        {
            if (!int.TryParse(response.Key, out var statusCode))
            {
                continue;
            }

            if (statusCode < 400 || statusCode >= 600)
            {
                continue;
            }

            var content = response.Value.Content;

            if (content is null || content.Count == 0)
            {
                continue;
            }

            var mediaType = content.Values.First();

            content.Clear();

            content["application/problem+json"] = mediaType;
        }
    }
}