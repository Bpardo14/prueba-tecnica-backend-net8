namespace PruebaTecnica.Api.DTOs;

/// <summary>
/// Resultado de la creación de un registro.
/// </summary>
public sealed class CrearDatoResponse
{
    /// <summary>
    /// Identificador generado por la secuencia de Oracle.
    /// </summary>
    public long Id { get; init; }
}