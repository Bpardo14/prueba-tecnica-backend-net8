using PruebaTecnica.Api.DTOs;

namespace PruebaTecnica.Api.Services;

public interface IDatoService
{
    Task<PaginacionResponse<DatoResponse>> ListarAsync(
        int pagina,
        CancellationToken cancellationToken);

    Task<DatoResponse?> ObtenerAsync(
        long id,
        CancellationToken cancellationToken);

    Task<CrearDatoResponse> CrearAsync(
        CrearDatoRequest request,
        CancellationToken cancellationToken);

    Task ActualizarDescripcionAsync(
        long id,
        ActualizarDescripcionRequest request,
        CancellationToken cancellationToken);

    Task EliminarAsync(
        long id,
        CancellationToken cancellationToken);
}