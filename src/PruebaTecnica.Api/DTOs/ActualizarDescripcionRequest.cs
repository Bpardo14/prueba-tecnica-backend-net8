using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PruebaTecnica.Api.DTOs;

/// <summary>
/// Solicitud de actualización exclusiva de la descripción.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ActualizarDescripcionRequest
{
    /// <summary>
    /// Nueva descripción. Puede ser nula y admite hasta 320 caracteres.
    /// </summary>
    [JsonRequired]
    [StringLength(320)]
    public string? Descripcion { get; init; }
}