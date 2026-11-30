using PruebaTecnica.Api.Models;

namespace PruebaTecnica.Api.Repositories;

public interface IDatoRepository
{
    Task<(IReadOnlyList<Dato> Datos, long TotalRegistros)> ListarAsync(
        int pagina,
        CancellationToken cancellationToken);

    Task<Dato?> ObtenerAsync(
        long id,
        CancellationToken cancellationToken);

    Task<long> CrearAsync(
        Dato dato,
        CancellationToken cancellationToken);

    Task ActualizarDescripcionAsync(
        long id,
        string? descripcion,
        CancellationToken cancellationToken);

    Task EliminarAsync(
        long id,
        CancellationToken cancellationToken);
}