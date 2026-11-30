namespace PruebaTecnica.Api.DTOs;

/// <summary>
/// Representa una respuesta paginada.
/// </summary>
/// <typeparam name="T">Tipo de los registros devueltos.</typeparam>
public sealed class PaginacionResponse<T>
{
    /// <summary>
    /// Número de página solicitada.
    /// </summary>
    public int PaginaActual { get; init; }

    /// <summary>
    /// Cantidad máxima de registros por página.
    /// </summary>
    public int TamanoPagina { get; init; }

    /// <summary>
    /// Cantidad total de registros disponibles.
    /// </summary>
    public long TotalRegistros { get; init; }

    /// <summary>
    /// Cantidad total de páginas disponibles.
    /// </summary>
    public long TotalPaginas { get; init; }

    /// <summary>
    /// Registros correspondientes a la página solicitada.
    /// </summary>
    public IReadOnlyList<T> Datos { get; init; } = Array.Empty<T>();
}