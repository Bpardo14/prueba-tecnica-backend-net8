namespace PruebaTecnica.Api.Models;

public sealed class Dato
{
    public long Id { get; init; }

    public string Codigo { get; init; } = string.Empty;

    public long Secuencia { get; init; }

    public DateTime FechaRecepcion { get; init; }

    public decimal Peso { get; init; }

    public string? Descripcion { get; init; }

    public long? TotalCodigo { get; init; }
}
