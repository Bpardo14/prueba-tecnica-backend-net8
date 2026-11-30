using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PruebaTecnica.Api.DTOs;

/// <summary>
/// Datos requeridos para crear un nuevo registro.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CrearDatoRequest : IValidatableObject
{
    /// <summary>
    /// Código del registro, con un máximo de 32 caracteres.
    /// </summary>
    [Required]
    [StringLength(32)]
    public string Codigo { get; init; } = string.Empty;

    /// <summary>
    /// Número de secuencia asociado al código.
    /// </summary>
    [Required]
    public long? Secuencia { get; init; }

    /// <summary>
    /// Fecha y hora de recepción.
    /// </summary>
    [Required]
    public DateTime? FechaRecepcion { get; init; }

    /// <summary>
    /// Peso del registro, con precisión máxima de cuatro decimales.
    /// </summary>
    [Required]
    public decimal? Peso { get; init; }

    /// <summary>
    /// Descripción opcional del registro.
    /// </summary>
    [StringLength(320)]
    public string? Descripcion { get; init; }

    /// <summary>
    /// Valida el rango y la precisión del peso.
    /// </summary>
    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (Peso.HasValue)
        {
            const decimal pesoMinimo = -999999999999999.9999m;
            const decimal pesoMaximo = 999999999999999.9999m;

            if (Peso.Value < pesoMinimo ||
                Peso.Value > pesoMaximo)
            {
                yield return new ValidationResult(
                    "El peso excede el rango permitido.",
                    new[] { nameof(Peso) });
            }

            if (decimal.Round(Peso.Value, 4) != Peso.Value)
            {
                yield return new ValidationResult(
                    "El peso admite un máximo de cuatro decimales.",
                    new[] { nameof(Peso) });
            }
        }
    }
}