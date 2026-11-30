using System.Text.Json.Serialization;

namespace PruebaTecnica.Api.DTOs;

/// <summary>
/// Representa un registro almacenado en Oracle.
/// </summary>
public sealed class DatoResponse
{
    /// <summary>
    /// Identificador único del registro.
    /// </summary>
    public long Id { get; init; }

    /// <summary>
    /// Código del registro.
    /// </summary>
    public string Codigo { get; init; } = string.Empty;

    /// <summary>
    /// Número de secuencia.
    /// </summary>
    public long Secuencia { get; init; }

    /// <summary>
    /// Fecha y hora de recepción.
    /// </summary>
    public DateTime FechaRecepcion { get; init; }

    /// <summary>
    /// Peso del registro.
    /// </summary>
    public decimal Peso { get; init; }

    /// <summary>
    /// Descripción opcional.
    /// </summary>
    public string? Descripcion { get; init; }

    /// <summary>
    /// Cantidad total de registros asociados al mismo código.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? TotalCodigo { get; init; }
}